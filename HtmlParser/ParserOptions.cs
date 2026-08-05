using System.Collections.Generic;

namespace NMyVision
{
	/// <summary>
	/// The syntax the parser should expect.
	/// </summary>
	public enum SyntaxMode
	{
		/// <summary>
		/// Standard HTML: implicit void tags, '{' is plain text.
		/// </summary>
		Html,
		/// <summary>
		/// JSX-like syntax: {expression} containers, spread attributes, fragments; no implicit void tags.
		/// </summary>
		Jsx
	}

	/// <summary>
	/// Options for the HtmlParser
	/// </summary>
	public class ParserOptions
	{
		/// <summary>
		/// The syntax the parser should expect. Defaults to Html.
		/// </summary>
		public SyntaxMode Mode { get; set; } = SyntaxMode.Html;

		/// <summary>
		/// Ignore whitespace when parsing. This should only affect whitespace outside elements.
		/// </summary>
		public bool IgnoreWhitespace { get; set; }

		/// <summary>
		/// These tags can be parsed as self closing tags without the '/' example <hr> instead of <hr />.
		/// </summary>
		public IEnumerable<string> SelfClosingTags { get; set; } = new[] { "area", "base", "br", "col", "embed", "hr", "img", "input", "keygen", "link", "menuitem", "meta", "param", "source", "track", "wbr" };

		/// <summary>
		/// Create the default instance fo ParseOptions object.
		/// </summary>
		public static ParserOptions Default => new ParserOptions { IgnoreWhitespace = true };

		/// <summary>
		/// Create an instance of ParserOptions configured for JSX-like syntax.
		/// </summary>
		public static ParserOptions Jsx => new ParserOptions { IgnoreWhitespace = true, Mode = SyntaxMode.Jsx };
	}
}
