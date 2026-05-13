using System;
using System.Text;

namespace CS2PerformanceSystem.Vdf
{
    public class VdfParser
    {
        private readonly string _s;
        private int _i;

        public VdfParser(string text)
        {
            _s = text ?? "";
            _i = 0;
        }

        public VdfNode Parse()
        {
            SkipWsAndComments();
            var root = new VdfNode { Key = "root" };

            while (!Eof())
            {
                SkipWsAndComments();
                if (Eof()) break;

                var key = ReadString();
                SkipWsAndComments();

                if (Peek() == '{')
                {
                    ReadChar('{');
                    var obj = new VdfNode { Key = key };
                    ParseObjectInto(obj);
                    root.Children[key] = obj;
                }
                else
                {
                    var val = ReadString();
                    root.Children[key] = new VdfNode { Key = key, Value = val };
                }

                SkipWsAndComments();
            }

            return root;
        }

        private void ParseObjectInto(VdfNode parent)
        {
            SkipWsAndComments();

            while (!Eof())
            {
                SkipWsAndComments();
                if (Peek() == '}')
                {
                    ReadChar('}');
                    return;
                }

                var key = ReadString();
                SkipWsAndComments();

                if (Peek() == '{')
                {
                    ReadChar('{');
                    var obj = new VdfNode { Key = key };
                    ParseObjectInto(obj);
                    parent.Children[key] = obj;
                }
                else
                {
                    var val = ReadString();
                    parent.Children[key] = new VdfNode { Key = key, Value = val };
                }

                SkipWsAndComments();
            }

            throw new FormatException("Unexpected EOF while parsing VDF object.");
        }

        private string ReadString()
        {
            SkipWsAndComments();
            if (Eof()) throw new FormatException("Unexpected EOF while reading string.");

            if (Peek() != '"')
                throw new FormatException($"Expected '\"' at position {_i}");

            _i++; // skip opening quote
            var sb = new StringBuilder();

            while (!Eof())
            {
                var c = _s[_i++];
                if (c == '"') break;

                // basic escape support
                if (c == '\\' && !Eof())
                {
                    var n = _s[_i++];
                    sb.Append(n);
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        private void SkipWsAndComments()
        {
            while (!Eof())
            {
                // whitespace
                while (!Eof() && char.IsWhiteSpace(Peek()))
                    _i++;

                // // comments
                if (!Eof() && Peek() == '/' && Peek(1) == '/')
                {
                    while (!Eof() && Peek() != '\n')
                        _i++;
                    continue;
                }

                break;
            }
        }

        private bool Eof() => _i >= _s.Length;

        private char Peek(int offset = 0) => (_i + offset < _s.Length) ? _s[_i + offset] : '\0';

        private void ReadChar(char expected)
        {
            SkipWsAndComments();
            if (Eof() || _s[_i] != expected)
                throw new FormatException($"Expected '{expected}' at position {_i}");
            _i++;
        }
    }
}