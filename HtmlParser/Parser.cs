using System;
using System.Collections.Generic;
using System.Linq;

namespace NMyVision
{
    public class HtmlParser
	{
		int index = 0;

		readonly ParserOptions options;

		bool Jsx => options.Mode == SyntaxMode.Jsx;

		public string Source { get; private set; }

		public HtmlParser(ParserOptions options = null)
		{
			this.options = options ?? ParserOptions.Default;
		}


		public IEnumerable<HtmlNode> Parse(string source)
		{
			this.Source = source ?? string.Empty;

			this.index = 0;

			return InternalParse();
		}

		bool Any => index < Source.Length;

		// '\0' at end of input so lookahead checks simply fail instead of throwing.
		char Current => index < Source.Length ? Source[index] : '\0';

		// Ordinal compare against the source at the current position; false when not enough input remains.
		bool PeekIs(string text)
			=> index + text.Length <= Source.Length
				&& string.CompareOrdinal(Source, index, text, 0, text.Length) == 0;

		private IEnumerable<HtmlNode> InternalParse(HtmlNode parent = null)
		{
			var list = new List<HtmlNode>();
			HtmlNode node = null;
			while (Any)
			{
				var c = Current;

				if (PeekIs("</"))
				{
					Dequeue(2);
					// JSX fragment close: </>
					var endTag = Current == '>' ? string.Empty : GetUpTo('>');
					if (parent != null)
						parent.EndTag = endTag;
					else if (node != null)
						node.EndTag = endTag;
					Dequeue();
					return list;
				}
				else if (PeekIs("<!--"))
				{
					var comment = GetComment();
					node = HtmlNode.CreateComment();
					node.Content = comment;
					list.Add(node);

				}
				else if (PeekIs("<!"))
				{
					node = CreateDocType();
					list.Add(node);
				}
				else if (c == '<')
				{
					node = HtmlNode.CreateElement(index);

					Dequeue();
					// JSX fragment open: <>
					node.Tag = (Jsx && Current == '>') ? string.Empty : GetTagName();

					if (Current == ' ' || Current == '\r')

						node.Attributes = GetAttributes();

					SkipSpace();

					if (!Any)
					{
						node.SetEndIndex(index, Source);
						list.Add(node);
						break;
					}

					// instantly closed
					if (node.Tag.Length > 0 && PeekIs("></"))
					{
						Dequeue(3);
						node.EndTag = GetUpTo('>');
						Dequeue();

						node.SetEndIndex(index, Source);
						list.Add(node);
					}
					// self closing element
					else if (PeekIs("/>"))
					{
						Dequeue(2);
						node.SelfClosing = true;
						node.SetEndIndex(index, Source);
						list.Add(node);
					}
					// self closing tags that don't have '/>' ie: <br> (HTML only; JSX has no implicit void tags)
					else if (!Jsx && Current == '>' && options.SelfClosingTags.Contains(node.Tag))
					{
						Dequeue();
						node.SelfClosing = true;
						list.Add(node);

					}
					else if (node.Tag.Equals("script", StringComparison.OrdinalIgnoreCase))
					{
						Dequeue(); // >
						node.Content = GetUpTo("</script");
						node.EndTag = "script";
						Dequeue(9); // </script>
						node.SetEndIndex(index, Source);
						list.Add(node);
					}
				}
				else if (c == '>')
				{
					Dequeue();
					node.AddChildren(InternalParse(node));
					node.SetEndIndex(index, Source);
					list.Add(node);
				}
				else if (Jsx && c == '{')
				{
					// JSX expression container in child position: <div>{ expr }</div>
					list.Add(HtmlNode.CreateExpression(GetBalancedBraces()));
				}
				else
				{
					var start = index;

					while (Any)
					{
						Dequeue();
						if (Any && (Current == '<' || (Jsx && Current == '{'))) break;

					}
					var text = Source.Substring(start, index - start);
					if (text.Trim().Length == 0)
					{
						if (options.IgnoreWhitespace == false)
							list.Add(HtmlNode.CreateWhiteSpace(text));

					}
					else
						list.Add(HtmlNode.CreateText(text));
				}

			}

			return list;
		}


		HtmlNode CreateDocType()
		{
			Dequeue(2);
			var text = GetUpTo('>');
			var type = HtmlNodeType.DocType;
			Dequeue();

			return new HtmlNode(type)
			{
				Content = text
			};
		}


		HtmlAttributeCollection GetAttributes()
		{
			var attrs = new HtmlAttributeCollection();

			if (!Any) return attrs;

			SkipSpace();

			if (Current == '/') return attrs;


			do
			{
				// JSX spread attribute: <div {...props}>
				if (Jsx && Current == '{')
				{
					var expr = GetBalancedBraces().Trim();
					if (expr.StartsWith("..."))
						attrs.Spreads.Add(expr.Substring(3).Trim());
					else
						attrs.Spreads.Add(expr);
				}
				else
					attrs.Add(GetAttribute());
				SkipSpace();

			} while (Any && Current != '>' && !PeekIs("/>"));

			return attrs;

			KeyValuePair<string, string> GetAttribute()
			{
				var name = GetUpTo('=', ' ', '>');

				if (Current == ' ' || Current == '>') return new KeyValuePair<string, string>(name, null);

				Dequeue();

				// JSX expression value: attr={ expr } — stored without braces, flagged via IsExpression
				if (Jsx && Current == '{')
				{
					attrs.AddExpression(name, GetBalancedBraces());
					return new KeyValuePair<string, string>(name, null);
				}

				if (Current == '>') return new KeyValuePair<string, string>(name, null);

				if (PeekIs("''") || PeekIs("\"\"") || PeekIs("``"))
				{
					Dequeue(2);
					return new KeyValuePair<string, string>(name, string.Empty);
				}

				if (Any)
				{
					// attr=value is valid so check for the scenerio
					if (Current == '\'' || Current == '"' || Current == '`')
					{
						var del = Dequeue();
						var value = GetUpTo(del);
						Dequeue();
						return new KeyValuePair<string, string>(name, value);
					}
					else
					{
						var value = GetUpTo(' ', '>', '<', '\'', '"', '=', '`');
						return new KeyValuePair<string, string>(name, value);
					}
				}

				return new KeyValuePair<string, string>(name, null);
			}
		}


		string GetTagName() => GetUpTo(' ', '>', '/', '\r', '\n');

		/// <summary>
		/// Consumes a { ... } block (opening brace included) and returns the inner text verbatim.
		/// Tracks nested braces and skips over ', " and ` string literals so braces inside them don't count.
		/// </summary>
		string GetBalancedBraces()
		{
			Dequeue(); // {
			var start = index;
			var depth = 1;
			char? quote = null;

			while (Any)
			{
				var c = Dequeue();

				if (quote != null)
				{
					if (c == '\\' && Any)
						Dequeue();
					else if (c == quote)
						quote = null;
				}
				else if (c == '\'' || c == '"' || c == '`')
					quote = c;
				else if (c == '{')
					depth++;
				else if (c == '}')
				{
					depth--;
					if (depth == 0) return Source.Substring(start, index - 1 - start);
				}
			}

			return Source.Substring(start);
		}

		string GetUpTo(params char[] chars)
			 => GetUpTo(() => chars.Contains(Current));

		string GetUpTo(string text)
			=> GetUpTo(() => PeekIs(text));

		string GetComment()
		{
			this.Dequeue(4);
			var text = GetUpTo("-->");
			this.Dequeue(3);
			return text;
		}

		string GetUpTo(Func<bool> fn)
		{
			var start = index;
			while (Any)
			{
				Dequeue();
				if (!Any) return Source.Substring(start);
				if (fn())
					break;
			}
			return Source.Substring(start, index - start);
		}

		void SkipSpace()
		{
			while (Any && (Current == ' ' || Current == '\r' || Current == '\n'))
				Dequeue();
		}

		char Dequeue()
			=> Source[index++];

		void Dequeue(int length)
			=> index += length;
	}
}
