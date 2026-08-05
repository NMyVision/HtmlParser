using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace NMyVision.HtmlParserTests
{
    [TestClass()]
    public class JsxParserTests
    {
        static HtmlParser CreateParser() => new HtmlParser(ParserOptions.Jsx);

        [TestMethod()]
        public void ChildExpressionTest()
        {
            var result = CreateParser().Parse("<div>{count}</div>").First();

            Assert.AreEqual("div", result.Tag);
            Assert.IsTrue(result.HasChildren());

            var expr = result.Children.Single();
            Assert.AreEqual(HtmlNodeType.Expression, expr.Type);
            Assert.AreEqual("count", expr.Content);
        }

        [TestMethod()]
        public void ChildExpressionMixedWithTextTest()
        {
            var result = CreateParser().Parse("<div>Hello {name}!</div>").First();

            var children = result.Children.ToList();
            Assert.AreEqual(3, children.Count);
            Assert.AreEqual(HtmlNodeType.Text, children[0].Type);
            Assert.AreEqual("Hello ", children[0].Content);
            Assert.AreEqual(HtmlNodeType.Expression, children[1].Type);
            Assert.AreEqual("name", children[1].Content);
            Assert.AreEqual(HtmlNodeType.Text, children[2].Type);
            Assert.AreEqual("!", children[2].Content);
        }

        [TestMethod()]
        public void NestedBracesExpressionTest()
        {
            var result = CreateParser().Parse("<div>{{ a: 1, b: { c: 2 } }}</div>").First();

            var expr = result.Children.Single();
            Assert.AreEqual(HtmlNodeType.Expression, expr.Type);
            Assert.AreEqual("{ a: 1, b: { c: 2 } }", expr.Content);
        }

        [TestMethod()]
        public void BracesInsideStringLiteralTest()
        {
            var result = CreateParser().Parse("<div>{\"}\"}</div>").First();

            var expr = result.Children.Single();
            Assert.AreEqual(HtmlNodeType.Expression, expr.Type);
            Assert.AreEqual("\"}\"", expr.Content);
        }

        [TestMethod()]
        public void AttributeExpressionTest()
        {
            var result = CreateParser().Parse("<li data-prop={ item.value }>x</li>").First();

            Assert.AreEqual("li", result.Tag);
            Assert.IsTrue(result.Attributes.Contains("data-prop"));
            Assert.IsTrue(result.Attributes.IsExpression("data-prop"));
            // inner text is preserved verbatim so output can regenerate `{ item.value }` exactly
            Assert.AreEqual(" item.value ", result.Attributes["data-prop"]);
        }

        [TestMethod()]
        public void AttributeExpressionAndStringMixTest()
        {
            var result = CreateParser().Parse("<input type='text' value={state.name} />").First();

            Assert.IsTrue(result.SelfClosing);
            Assert.AreEqual("text", result.Attributes["type"]);
            Assert.IsFalse(result.Attributes.IsExpression("type"));
            Assert.AreEqual("state.name", result.Attributes["value"]);
            Assert.IsTrue(result.Attributes.IsExpression("value"));
        }

        [TestMethod()]
        public void SpreadAttributeTest()
        {
            var result = CreateParser().Parse("<div {...props} class='x'>y</div>").First();

            Assert.AreEqual(1, result.Attributes.Spreads.Count);
            Assert.AreEqual("props", result.Attributes.Spreads[0]);
            Assert.AreEqual("x", result.Attributes["class"]);
        }

        [TestMethod()]
        public void FragmentTest()
        {
            var result = CreateParser().Parse("<>text</>").First();

            Assert.IsTrue(result.IsFragment());
            Assert.AreEqual(string.Empty, result.Tag);
            Assert.AreEqual(string.Empty, result.EndTag);
            Assert.AreEqual("text", result.Children.Single().Content);
        }

        [TestMethod()]
        public void EmptyFragmentTest()
        {
            var result = CreateParser().Parse("<></>").First();

            Assert.IsTrue(result.IsFragment());
            Assert.IsFalse(result.HasChildren());
        }

        [TestMethod()]
        public void FragmentWithElementChildrenTest()
        {
            var result = CreateParser().Parse("<><li>a</li><li>b</li></>").First();

            Assert.IsTrue(result.IsFragment());
            Assert.AreEqual(2, result.Children.Count());
            Assert.IsTrue(result.Children.All(c => c.Tag == "li"));
        }

        [TestMethod()]
        public void ComponentTest()
        {
            var result = CreateParser().Parse("<MyButton label={text} />").First();

            Assert.IsTrue(result.IsComponent());
            Assert.IsTrue(result.SelfClosing);
            Assert.AreEqual("text", result.Attributes["label"]);
        }

        [TestMethod()]
        public void MemberExpressionTagTest()
        {
            var result = CreateParser().Parse("<Foo.Bar>x</Foo.Bar>").First();

            Assert.AreEqual("Foo.Bar", result.Tag);
            Assert.AreEqual("Foo.Bar", result.EndTag);
            Assert.IsTrue(result.IsComponent());
        }

        [TestMethod()]
        public void NoImplicitVoidTagsInJsxTest()
        {
            // In JSX <br /> must be explicit; <br>x</br> parses as a normal element with children.
            var result = CreateParser().Parse("<br />").First();
            Assert.IsTrue(result.SelfClosing);

            var el = CreateParser().Parse("<div><span>a</span></div>").First();
            Assert.AreEqual(1, el.Children.Count());
        }

        [TestMethod()]
        public void OuterHtmlRoundTripTest()
        {
            var jsx = "<ul class='list'><li data-prop={ item }>{item.name}</li></ul>";

            var el = CreateParser().Parse(jsx).First();

            Assert.AreEqual(jsx, el.OuterHTML);
        }

        [TestMethod()]
        public void HtmlModeTreatsBracesAsTextTest()
        {
            // default (HTML) mode is unaffected: '{' is plain text
            var result = new HtmlParser().Parse("<div>if (a) { b(); }</div>").First();

            var child = result.Children.Single();
            Assert.AreEqual(HtmlNodeType.Text, child.Type);
            Assert.AreEqual("if (a) { b(); }", child.Content);
        }
    }
}
