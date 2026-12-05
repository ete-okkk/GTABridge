using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace GTABridge.CommandGen
{
    internal static class Naming
    {
        private static readonly char[] Separators =
        {
            '_', '-', ' ', '.', '+', '\\', '/', ':', '(', ')', '\t',
        };

        private static readonly HashSet<string> Keywords = new HashSet<string>(
            ("abstract,as,base,bool,break,byte,case,catch,char,checked,class,const,continue," +
             "decimal,default,delegate,do,double,else,enum,event,explicit,extern,false,finally," +
             "fixed,float,for,foreach,goto,if,implicit,in,int,interface,internal,is,lock,long," +
             "namespace,new,null,object,operator,out,override,params,private,protected,public," +
             "readonly,ref,return,sbyte,sealed,short,sizeof,stackalloc,static,string,struct," +
             "switch,this,throw,true,try,typeof,uint,ulong,unchecked,unsafe,ushort,using," +
             "virtual,void,volatile,while").Split(','),
            StringComparer.Ordinal);

        /// <summary>PascalCase determinista para nombres de modelo del .ide.</summary>
        public static string Pascal(string name)
        {
            string[] parts = name.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder();
            foreach (string part in parts)
            {
                bool acronym = part.Length >= 2 && part.All(c => char.IsDigit(c) || char.IsUpper(c)) &&
                               part.Any(char.IsLetter);
                if (acronym)
                {
                    sb.Append(part);
                }
                else
                {
                    sb.Append(char.ToUpperInvariant(part[0]));
                    if (part.Length > 1)
                        sb.Append(part.Substring(1).ToLowerInvariant());
                }
            }

            return Finish(sb.ToString(), "Model");
        }

        /// <summary>PascalCase sin conservar acronimos: CONSTRU -&gt; Constru.</summary>
        public static string Title(string name)
        {
            string[] parts = name.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            var sb = new StringBuilder();
            foreach (string part in parts)
            {
                sb.Append(char.ToUpperInvariant(part[0]));
                if (part.Length > 1)
                    sb.Append(part.Substring(1).ToLowerInvariant());
            }

            return Finish(sb.ToString(), "Zone");
        }

        /// <summary>Clave GXT: se conserva tal cual si es un identificador C# valido.</summary>
        public static string Gxt(string key)
        {
            if (IsIdentifier(key))
                return AvoidKeyword(key);

            var sb = new StringBuilder();
            foreach (char c in key)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');

            string value = sb.ToString();
            if (value.Length == 0)
                value = "Key";
            if (char.IsDigit(value[0]))
                value = "_" + value;
            return AvoidKeyword(value);
        }

        /// <summary>Identificador C# válido para un nombre de metodo o parametro.</summary>
        public static string Identifier(string value)
        {
            return Finish(value ?? string.Empty, "Member");
        }

        public static bool IsIdentifier(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            if (!char.IsLetter(value[0]) && value[0] != '_')
                return false;
            for (int i = 1; i < value.Length; i++)
            {
                if (!char.IsLetterOrDigit(value[i]) && value[i] != '_')
                    return false;
            }

            return true;
        }

        private static string Finish(string value, string fallback)
        {
            if (value.Length == 0)
                value = fallback;
            if (char.IsDigit(value[0]))
                value = "_" + value;
            return AvoidKeyword(value);
        }

        private static string AvoidKeyword(string value)
        {
            return Keywords.Contains(value) ? value + "_" : value;
        }

        public static List<(string Identifier, string Original)> Unique(
            IEnumerable<(string Original, string Identifier)> entries, string catalog)
        {
            var byIdentifier = new Dictionary<string, string>(StringComparer.Ordinal);
            var result = new List<(string, string)>();
            foreach (var entry in entries)
            {
                string previous;
                if (byIdentifier.TryGetValue(entry.Identifier, out previous))
                {
                    if (string.Equals(previous, entry.Original, StringComparison.OrdinalIgnoreCase))
                        continue;
                    throw new InvalidOperationException(
                        "colision de nombre en " + catalog + ": '" + previous + "' y '" +
                        entry.Original + "' generan ambos '" + entry.Identifier + "'.\n" +
                        "        Anade un alias manual o renombra uno de los dos.");
                }

                byIdentifier.Add(entry.Identifier, entry.Original);
                result.Add((entry.Identifier, entry.Original));
            }

            return result;
        }
    }
}
