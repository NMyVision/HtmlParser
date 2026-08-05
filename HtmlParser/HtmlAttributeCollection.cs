using System;
using System.Collections.Generic;

namespace NMyVision
{
	public class HtmlAttributeCollection : Dictionary<string, string>
	{
		private HashSet<string> expressionKeys;

		internal void Add(KeyValuePair<string, string> kv)
		{
			var key = kv.Key;

			if (!this.ContainsKey(key))
			{
				this.Add(key, kv.Value);
			}
		}

		internal void AddExpression(string key, string expression)
		{
			if (this.ContainsKey(key)) return;

			this.Add(key, expression);

			(expressionKeys ?? (expressionKeys = new HashSet<string>())).Add(key);
		}

		public bool Contains(string key)
			=> this.ContainsKey(key);

		/// <summary>
		/// True when the attribute value was a JSX expression ({expr}) rather than a string literal.
		/// The stored value is the expression text without the surrounding braces.
		/// </summary>
		public bool IsExpression(string key)
			=> expressionKeys?.Contains(key) ?? false;

		/// <summary>
		/// JSX spread attributes ({...expr}); each entry is the expression text after the dots.
		/// </summary>
		public List<string> Spreads { get; } = new List<string>();
	}
}
