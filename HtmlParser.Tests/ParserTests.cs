using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace NMyVision.HtmlParserTests
{
    [TestClass()]
    public class ParserTests
    {
        [TestMethod()]
        public void SimpleParseTest()
        {
            var hp = new HtmlParser();

            var result = hp.Parse("<div/>").First();

            Assert.AreEqual(result.Tag, "div");

            Assert.IsFalse(result.Attributes.Any());

            Assert.IsFalse(result.HasAttributes());

            Assert.IsFalse(result.HasChildren());
        }

        [TestMethod()]
        public void SimpleParse2Test()
        {
            var hp = new HtmlParser();

            var result = hp.Parse("<div />").First();

            Assert.AreEqual(result.Tag, "div");

            Assert.IsFalse(result.Attributes.Any());

            Assert.IsFalse(result.HasAttributes());

            Assert.IsFalse(result.HasChildren());
        }

        [TestMethod()]
        public void AttributeTest()
        {
            var hp = new HtmlParser();

            var result = hp.Parse("<input type='text' required />").First();

            Assert.AreEqual(result.Tag, "input");

            Assert.IsTrue(result.Attributes.Contains("type"));

            Assert.AreEqual(result.Attributes["type"], "text");


            Assert.IsTrue(result.HasAttributes());

            Assert.IsFalse(result.HasChildren());
        }


        [TestMethod()]
        public void Parse_MultilineCommentBeforeSvg_ReturnsBothRootNodes()
        {
            const string markup = """
                <!--
                category: Text
                tags: [ab-test, split-test, experiment, variant, comparison, compare, swap, testing, versus, a, b]
                version: "1.76"
                unicode: "f25f"
                -->
                <svg
                  xmlns="http://www.w3.org/2000/svg"
                  width="24"
                  height="24"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="2"
                  stroke-linecap="round"
                  stroke-linejoin="round"
                >
                  <path d="M16 21h3c.81 0 1.48 -.67 1.48 -1.48l.02 -.02c0 -.82 -.69 -1.5 -1.5 -1.5h-3v3" />
                  <path d="M16 15h2.5c.84 -.01 1.5 .66 1.5 1.5s-.66 1.5 -1.5 1.5h-2.5v-3" />
                  <path d="M4 9v-4c0 -1.036 .895 -2 2 -2s2 .964 2 2v4" />
                  <path d="M2.99 11.98a9 9 0 0 0 9 9m9 -9a9 9 0 0 0 -9 -9" />
                  <path d="M8 7h-4" />
                </svg>
                """;

            var nodes = new HtmlParser().Parse(markup).ToArray();

            Assert.AreEqual(2, nodes.Length);
            Assert.AreEqual(HtmlNodeType.Comment, nodes[0].Type);
            StringAssert.Contains(nodes[0].Content, "unicode: \"f25f\"");
            var svg = nodes[1];
            Assert.AreEqual(HtmlNodeType.Element, svg.Type);
            Assert.AreEqual("svg", svg.Tag);
            Assert.AreEqual("0 0 24 24", svg.Attributes["viewBox"]);
            Assert.AreEqual(5, svg.Children.Count());
            Assert.IsTrue(svg.Children.All(child => child.Tag == "path" && child.SelfClosing));
        }

        [TestMethod()]
        public void MultipleRunsTest()
        {
            string markup = @"
                <svg viewBox='0 0 64 64' xmlns='http://www.w3.org/2000/svg' fill-rule='evenodd' clip-rule='evenodd' stroke-linejoin='round' stroke-miterlimit='2'>
                  <path d='M10 10h6.022l29.242 44h-5.802L22.586 28.584V54H10V10zm44 44h-6.023L18.735 10h5.802l16.876 25.416V10H54v44z' fill='#4664a9' fill-rule='nonzero'/>
                </svg>";
         
            var parser = new HtmlParser();

            var el = parser.Parse(markup).First();

            parser.Parse(markup).First().Children.First();

            Assert.IsTrue(el.HasChildren());

        }

        [TestMethod()]
        public void LargeHtml()
        {
            var html = @"<html lang=""en"">
    <head>
        <title>Pug</title>
        <script type=""text/javascript""> if (foo) bar(1 + 5) </script>
    </head>
    <body>
        <h1>Pug - node template engine</h1>
        <div id=""container"" class=""col"">
            <p>You are amazing</p>
            <p>Pug is a terse and simple templating language.</p>
        </div>
    </body>
</html>";

            var el = new HtmlParser().Parse(html).First();

            Assert.AreEqual(html, el.OuterHTML);
        }
        [TestMethod()]
        public void EmptyAttribute()
        {
            var html = "<h1 class=''  data-text='base'>Base</h1>";

            var el = new HtmlParser().Parse(html).First();

            Assert.AreEqual(html, el.OuterHTML);

            Assert.AreEqual("h1", el.EndTag);

            Assert.AreEqual(2, el.Attributes.Count);

        }

        [TestMethod()]
        public void EmptyAttributeNoValue()
        {
            var html = "<h1 required>Base</h1>";

            var el = new HtmlParser().Parse(html).First();

            Assert.AreEqual(html, el.OuterHTML);

            Assert.AreEqual("h1", el.EndTag);

            Assert.AreEqual(1, el.Attributes.Count);
        }

        [TestMethod()]
        public void TemplateStringAttribute()
        {
            var html = "<input data-json=` { \"very - long\": \"piece of\" }` />";

            var el = new HtmlParser().Parse(html).First();

            Assert.AreEqual(html, el.OuterHTML);

            Assert.AreEqual("input", el.Tag);

            Assert.AreEqual(1, el.Attributes.Count);

        }

        [TestMethod()]
        public void AttributesOnLineAfterTagNameWithLfTest()
        {
            var hp = new HtmlParser();

            var result = hp.Parse("<svg\n  width=\"24\"\n  height=\"24\"\n>\n</svg>").First();

            Assert.AreEqual("svg", result.Tag);
            Assert.AreEqual(2, result.Attributes.Count);
        }
    }
}
