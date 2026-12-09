using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KoiKoiKR
{
    /// <summary>
    /// 번역 파일 전용 최소 JSON 파서. 객체·문자열·숫자·true/false/null·배열을 지원.
    /// 객체는 Dictionary&lt;string, object&gt;, 배열은 List&lt;object&gt;, 숫자는 double 로 돌려준다.
    /// (게임에 든 JSON 라이브러리에 의존하지 않기 위해 직접 구현)
    /// </summary>
    internal sealed class MiniJson
    {
        private readonly string _s;
        private int _p;

        private MiniJson(string s) { _s = s; }

        public static object Parse(string text)
        {
            var j = new MiniJson(text);
            if (j._s.Length > 0 && j._s[0] == '﻿') j._p = 1;
            var v = j.Value();
            j.Ws();
            if (j._p != j._s.Length) throw j.Err("JSON 뒤에 남은 내용");
            return v;
        }

        private FormatException Err(string msg) { return new FormatException(msg + " (위치 " + _p + ")"); }

        private void Ws() { while (_p < _s.Length && char.IsWhiteSpace(_s[_p])) _p++; }

        private object Value()
        {
            Ws();
            if (_p >= _s.Length) throw Err("JSON이 갑자기 끝남");
            var c = _s[_p];
            if (c == '{') return Obj();
            if (c == '[') return Arr();
            if (c == '"') return Str();
            if (Lit("true")) return true;
            if (Lit("false")) return false;
            if (Lit("null")) return null;
            return Num();
        }

        private bool Lit(string w)
        {
            if (string.CompareOrdinal(_s, _p, w, 0, w.Length) != 0) return false;
            _p += w.Length;
            return true;
        }

        private Dictionary<string, object> Obj()
        {
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            _p++; Ws();
            if (_s[_p] == '}') { _p++; return d; }
            while (true)
            {
                Ws();
                if (_s[_p] != '"') throw Err("키는 문자열이어야 함");
                var k = Str(); Ws();
                if (_s[_p] != ':') throw Err("':' 필요");
                _p++;
                d[k] = Value(); Ws();
                if (_s[_p] == ',') { _p++; continue; }
                if (_s[_p] == '}') { _p++; return d; }
                throw Err("',' 또는 '}' 필요");
            }
        }

        private List<object> Arr()
        {
            var l = new List<object>();
            _p++; Ws();
            if (_s[_p] == ']') { _p++; return l; }
            while (true)
            {
                l.Add(Value()); Ws();
                if (_s[_p] == ',') { _p++; continue; }
                if (_s[_p] == ']') { _p++; return l; }
                throw Err("',' 또는 ']' 필요");
            }
        }

        private string Str()
        {
            var sb = new StringBuilder();
            _p++;
            while (true)
            {
                if (_p >= _s.Length) throw Err("문자열이 닫히지 않음");
                var c = _s[_p++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                var e = _s[_p++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        sb.Append((char)int.Parse(_s.Substring(_p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        _p += 4;
                        break;
                    default: throw Err("알 수 없는 이스케이프 \\" + e);
                }
            }
        }

        private double Num()
        {
            var start = _p;
            while (_p < _s.Length && "+-0123456789.eE".IndexOf(_s[_p]) >= 0) _p++;
            if (start == _p) throw Err("알 수 없는 값");
            return double.Parse(_s.Substring(start, _p - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
