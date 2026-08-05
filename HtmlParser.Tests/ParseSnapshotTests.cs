using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VerifyMSTest;

namespace NMyVision.HtmlParserTests
{
    /// <summary>
    /// Snapshot tests: each test pins the entire parse tree (types, tags, attributes,
    /// expression flags, spreads, self-closing, end tags) to a .verified.txt file.
    /// Nodes are projected explicitly so JSX metadata that lives outside normal
    /// properties (IsExpression, Spreads) shows up in the snapshot.
    /// </summary>
    [TestClass]
    public partial class ParseSnapshotTests : VerifyBase
    {
        Task VerifyParse(string source, ParserOptions options = null)
            => Verify(new
            {
                Source = source,
                Nodes = new HtmlParser(options).Parse(source).Select(Project).ToList()
            });

        static Dictionary<string, object> Project(HtmlNode n)
        {
            var d = new Dictionary<string, object>
            {
                ["Type"] = n.Type.ToString()
            };

            if (n.Type == HtmlNodeType.Element)
                d["Tag"] = n.IsFragment() ? "<fragment>" : n.Tag;

            if (!string.IsNullOrEmpty(n.EndTag))
                d["EndTag"] = n.EndTag;

            if (n.SelfClosing)
                d["SelfClosing"] = true;

            if (n.Content != null)
                d["Content"] = n.Content;

            if (n.HasAttributes())
                d["Attributes"] = n.Attributes
                    .Select(a => new Dictionary<string, object>
                    {
                        ["Name"] = a.Key,
                        ["Value"] = a.Value,
                        ["IsExpression"] = n.Attributes.IsExpression(a.Key)
                    })
                    .ToList();

            if (n.Attributes?.Spreads.Any() ?? false)
                d["Spreads"] = n.Attributes.Spreads;

            if (n.HasChildren())
                d["Children"] = n.Children.Select(Project).ToList();

            return d;
        }

        [TestMethod]
        public Task Html_Document()
            => VerifyParse(@"<!DOCTYPE html>
<html lang=""en"">
    <head>
        <title>Pug</title>
        <script type=""text/javascript""> if (foo) { bar(1 + 5) } </script>
    </head>
    <body>
        <!-- header -->
        <h1>Pug - node template engine</h1>
        <div id=""container"" class=""col"">
            <p>You are amazing</p>
            <input type='text' required />
            <br>
        </div>
    </body>
</html>");

        [TestMethod]
        public Task Jsx_Component()
            => VerifyParse(@"<TodoList items={todos} {...listProps}>
    <header class='top'>{title}</header>
    <ul>
        <li data-prop={ item.value } hidden={!visible}>{item.name} ({item.count})</li>
    </ul>
    <Footer.Copyright year={new Date().getFullYear()} />
</TodoList>", ParserOptions.Jsx);

        [TestMethod]
        public Task Jsx_Fragment_And_Expressions()
            => VerifyParse("<>{items.map(i => <span key={i.id}>{i.label}</span>)}<hr /></>", ParserOptions.Jsx);

        [TestMethod]
        public Task Jsx_Brace_Edge_Cases()
            => VerifyParse("<div a={{ x: 1, y: { z: 2 } }} b={\"}\"} c={`\\`}`}>{'{'}literal</div>", ParserOptions.Jsx);
    }
}
