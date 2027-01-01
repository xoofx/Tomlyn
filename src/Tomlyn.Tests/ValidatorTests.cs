// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license. 
// See license.txt file in the project root for full license information.
using NUnit.Framework;
using Tomlyn.Parsing;

namespace Tomlyn.Tests
{
    public class ValidatorTests
    {
        [Test]
        public void TestNoErrors()
        {
            var input = @"a = 1";
            var doc = SyntaxParser.Parse(input);
            Assert.False(doc.HasErrors, "The document should not have any errors");
            var docAsStr = doc.ToString();
            Assert.AreEqual(input, docAsStr);
        }

        [Test]
        public void TestRedefineKey()
        {
            var input = @"a = 1
a = true
";
            var doc = SyntaxParser.Parse(input);
            var roundTrip = doc.ToString();
            StandardTests.Dump(input, doc, roundTrip);
            Assert.True(doc.HasErrors, "The document should have errors");
        }

        [Test]
        public void TestRedefineKeyAndTable()
        {
            var input = @"a = 1
[a]
b = 1
";
            var doc = SyntaxParser.Parse(input);
            var roundTrip = doc.ToString();
            StandardTests.Dump(input, doc, roundTrip);
            Assert.True(doc.HasErrors, "The document should have errors");
        }


        [Test]
        public void TestTableArray()
        {
            var input = @"[[a]]
b = 1
[[a]]
b = true
";
            var doc = SyntaxParser.Parse(input);
            var roundTrip = doc.ToString();
            StandardTests.Dump(input, doc, roundTrip);
            Assert.False(doc.HasErrors, "The document should not have any errors");
        }


        [TestCase("color = { red = 2 }")]
        [TestCase("color.red = 2")]
        [TestCase("color = 2")]
        public void Parse_SubtableInPreviousArrayElement_AllowsSameKey(string nextEntry)
        {
            var input = "[[fruit]]\n[fruit.color]\nred = 1\n[[fruit]]\n" + nextEntry;

            var doc = SyntaxParser.Parse(input, validate: true);

            Assert.False(doc.HasErrors, doc.Diagnostics.ToString());
        }

        [TestCase("a = [{v=1}, {v=1,v=2}]", "a.[1].v")]
        [TestCase("a = [0, [{v=1,v=2}]]", "a.[1].[0].v")]
        public void Parse_DuplicateInArray_ReportsOnlyContainingIndices(string input, string path)
        {
            var doc = SyntaxParser.Parse(input, validate: true);

            StringAssert.Contains($"`{path}`", doc.Diagnostics.ToString());
        }

        [Test]
        public void Parse_NestedArrayOfTables_ScopesSubtablesToLatestElement()
        {
            var input = "[[fruit]]\n[[fruit.variety]]\n[fruit.variety.color]\nred = 1\n" +
                        "[[fruit.variety]]\ncolor = 2";

            var doc = SyntaxParser.Parse(input, validate: true);

            Assert.False(doc.HasErrors, doc.Diagnostics.ToString());
        }

        [TestCase("")]
        [TestCase("size = 3\n")]
        public void Parse_SubtableInCurrentArrayElement_RejectsRedefinition(string interveningKey)
        {
            var input = "[[fruit]]\ncolor = 1\n" + interveningKey + "[fruit.color]\nred = 2";

            var doc = SyntaxParser.Parse(input, validate: true);

            Assert.True(doc.HasErrors);
        }

        [Test]
        public void TestTableArrayNested()
        {
            var input = @"[[a]]
b = 1
[[a.c]]
b = true
";
            var doc = SyntaxParser.Parse(input);
            var roundTrip = doc.ToString();
            StandardTests.Dump(input, doc, roundTrip);
            Assert.False(doc.HasErrors, "The document should not have any errors");
        }


        [Test]
        public void TestTableArrayAndInvalidTable()
        {
            var input = @"[[a]]
b = 1
[[a.b]]
c = true
[a.b]
d = true
";
            var doc = SyntaxParser.Parse(input);
            var roundTrip = doc.ToString();
            StandardTests.Dump(input, doc, roundTrip);
            Assert.True(doc.HasErrors, "The document should have errors");
        }

        [Test]
        public void TestAllowTab()
        {
            var input = "";
            input += "tab_multiline_basic=\"\"\"\t\"\"\"\n";
            input += "tab_singleline_literal='\t'\n";
            input += "tab_multiline_literal='''\t'''\n";
            var doc = SyntaxParser.Parse(input);
            Assert.False(doc.HasErrors, "The document should not have errors");
        }

    }
}
