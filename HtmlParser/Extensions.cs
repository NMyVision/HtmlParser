using System;
using System.Collections.Generic;
using System.Linq;

namespace NMyVision
{
	public static partial class Extensions
	{
		/// <summary>
		/// Returns the next <paramref name="take"/> characters of the queue without consuming them.
		/// </summary>
		[Obsolete("No longer used by HtmlParser; the parser reads the source string directly. This will be removed in a future release.")]
		public static string Peek(this Queue<char> queue, int take) => new String(queue.Take(take).ToArray());
	}
}
