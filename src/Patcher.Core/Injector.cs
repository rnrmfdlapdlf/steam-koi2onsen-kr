using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

namespace KoiKoiKR.Patcher
{
    /// <summary>Assembly-CSharp에 KoiKoiKR.Hooks 호출을 심는다. 대상이 하나라도 없으면 아무것도 바꾸지 않고 예외.</summary>
    public static class Injector
    {
        public const string MarkerNamespace = "KoiKoiKR.Patched";
        public const string MarkerType = "Marker";
        public const string MarkerField = "ApiVersion";

        public static bool IsPatched(ModuleDefinition module, out int apiVersion)
        {
            apiVersion = 0;
            var t = module.GetType(MarkerNamespace, MarkerType);
            if (t == null) return false;
            var f = t.Fields.FirstOrDefault(x => x.Name == MarkerField);
            if (f != null && f.Constant is int v) apiVersion = v;
            return true;
        }

        /// <summary>
        /// hooksModule: 함께 배포하는 KoiKoiKR.dll. 시그니처 대조용으로만 읽는다.
        /// </summary>
        public static void Inject(ModuleDefinition module, ModuleDefinition hooksModule, Action<string> log)
        {
            if (IsPatched(module, out _)) throw new InvalidOperationException("이미 패치된 DLL입니다. 원본에서 다시 시작해야 합니다.");

            var hooksTypeDef = hooksModule.GetType(HookSpec.HooksNamespace + "." + HookSpec.HooksType)
                               ?? throw new InvalidOperationException("KoiKoiKR.dll에 KoiKoiKR.Hooks 타입이 없습니다.");
            CheckApiVersion(hooksTypeDef);

            // 1) 대상 메서드를 모두 먼저 찾고 검증 (하나라도 실패하면 아무것도 안 바꿈)
            var plan = new List<(HookSpec spec, MethodDefinition target, TypeReference[] hookParams, TypeReference hookReturn)>();
            foreach (var spec in HookSpec.All)
            {
                var type = module.GetType(spec.TargetType) ?? throw new InvalidOperationException("대상 타입 없음: " + spec.TargetType);
                var matches = type.Methods.Where(m => m.Name == spec.TargetMethod && m.Parameters.Count == spec.TargetParamCount && m.HasBody).ToList();
                if (matches.Count != 1) throw new InvalidOperationException($"대상 메서드를 하나로 특정할 수 없음({matches.Count}개): {spec}");
                var target = matches[0];

                TypeReference[] p; TypeReference r;
                if (spec.Kind == HookKind.ReturnFilter || spec.Kind == HookKind.ReturnFilterWithParam0)
                {
                    if (target.ReturnType.MetadataType == MetadataType.Void) throw new InvalidOperationException("반환값이 없는 메서드: " + spec);
                    r = target.ReturnType;
                    p = spec.Kind == HookKind.ReturnFilter
                        ? new[] { target.ReturnType }
                        : new[] { target.ReturnType, target.Parameters[0].ParameterType };
                }
                else
                {
                    p = new[] { target.HasThis ? (TypeReference)target.DeclaringType : target.Parameters[0].ParameterType };
                    r = module.TypeSystem.Void;
                }

                var hookDef = hooksTypeDef.Methods.SingleOrDefault(m => m.Name == spec.HookMethod)
                              ?? throw new InvalidOperationException("KoiKoiKR.Hooks에 메서드 없음: " + spec.HookMethod);
                bool sigOk = hookDef.IsStatic && hookDef.IsPublic && hookDef.Parameters.Count == p.Length
                             && hookDef.ReturnType.FullName == r.FullName;
                for (int i = 0; sigOk && i < p.Length; i++)
                    sigOk = hookDef.Parameters[i].ParameterType.FullName == p[i].FullName;
                if (!sigOk)
                    throw new InvalidOperationException($"훅 시그니처 불일치: {spec} (기대: {r.FullName} ({string.Join(", ", p.Select(x => x.FullName))}))");

                plan.Add((spec, target, p, r));
            }

            // 2) KoiKoiKR 어셈블리 참조와 Hooks 타입 참조 (이름 기반)
            var asmRef = module.AssemblyReferences.FirstOrDefault(a => a.Name == HookSpec.HooksAssembly);
            if (asmRef == null)
            {
                asmRef = new AssemblyNameReference(HookSpec.HooksAssembly, new Version(1, 0, 0, 0));
                module.AssemblyReferences.Add(asmRef);
            }
            var hooksTypeRef = new TypeReference(HookSpec.HooksNamespace, HookSpec.HooksType, module, asmRef);

            // 3) 삽입
            foreach (var (spec, target, p, r) in plan)
            {
                var hookRef = new MethodReference(spec.HookMethod, r, hooksTypeRef) { HasThis = false };
                foreach (var pt in p) hookRef.Parameters.Add(new ParameterDefinition(pt));

                var body = target.Body;
                body.SimplifyMacros();
                var il = body.GetILProcessor();
                var rets = body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList();
                if (rets.Count == 0) throw new InvalidOperationException("ret 명령이 없음: " + spec);

                foreach (var ret in rets)
                {
                    // ret 자체를 훅 호출 시퀀스의 첫 명령으로 바꾼다 → 분기·예외 블록이 가리키는 대상이 그대로 유지된다.
                    if (spec.Kind == HookKind.ReturnFilter)
                    {
                        ret.OpCode = OpCodes.Call; ret.Operand = hookRef;
                        il.InsertAfter(ret, il.Create(OpCodes.Ret));
                    }
                    else if (spec.Kind == HookKind.ReturnFilterWithParam0)
                    {
                        // 스택: [result] → ldarg param0 → [result, param0] → call → [result'] → ret
                        ret.OpCode = OpCodes.Ldarg; ret.Operand = target.Parameters[0];
                        var call = il.Create(OpCodes.Call, hookRef);
                        il.InsertAfter(ret, call);
                        il.InsertAfter(call, il.Create(OpCodes.Ret));
                    }
                    else
                    {
                        ret.OpCode = OpCodes.Ldarg_0; ret.Operand = null;
                        var call = il.Create(OpCodes.Call, hookRef);
                        il.InsertAfter(ret, call);
                        il.InsertAfter(call, il.Create(OpCodes.Ret));
                    }
                }
                body.OptimizeMacros();
                log?.Invoke($"  삽입: {spec}  (ret {rets.Count}곳)");
            }

            // 4) 패치 표식
            var marker = new TypeDefinition(MarkerNamespace, MarkerType,
                TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.Class,
                module.TypeSystem.Object);
            marker.Fields.Add(new FieldDefinition(MarkerField, FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault, module.TypeSystem.Int32)
            { Constant = HookSpec.ApiVersion });
            module.Types.Add(marker);
        }

        /// <summary>패치 결과 검증: 표식 + 각 대상 메서드에 훅 호출이 있는지.</summary>
        public static List<string> Verify(ModuleDefinition module)
        {
            var problems = new List<string>();
            if (!IsPatched(module, out var v)) problems.Add("패치 표식 없음");
            else if (v != HookSpec.ApiVersion) problems.Add("API 버전 불일치: " + v);
            foreach (var spec in HookSpec.All)
            {
                var t = module.GetType(spec.TargetType);
                var m = t?.Methods.FirstOrDefault(x => x.Name == spec.TargetMethod && x.Parameters.Count == spec.TargetParamCount);
                bool ok = m != null && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference mr
                    && mr.Name == spec.HookMethod && mr.DeclaringType.FullName == HookSpec.HooksNamespace + "." + HookSpec.HooksType);
                if (!ok) problems.Add("훅 호출 없음: " + spec);
            }
            return problems;
        }

        private static void CheckApiVersion(TypeDefinition hooksType)
        {
            var f = hooksType.Fields.FirstOrDefault(x => x.Name == "ApiVersion");
            if (f == null || !(f.Constant is int v) || v != HookSpec.ApiVersion)
                throw new InvalidOperationException("KoiKoiKR.dll의 Hooks.ApiVersion이 패처와 다릅니다.");
        }
    }
}
