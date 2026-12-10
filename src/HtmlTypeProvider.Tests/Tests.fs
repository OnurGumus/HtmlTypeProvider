module HtmlTypeProvider.Tests

open Expecto
open HtmlTypeProvider

// ============================================================
// Type aliases (must be at module level for type providers)
// ============================================================

type InlineSimple = HtmlTypeProvider.Template<"<div>${Content}</div>">
type InlineAttr = HtmlTypeProvider.Template<"""<div class="${Cls}">text</div>""">
type InlineMixed = HtmlTypeProvider.Template<"""<div class="prefix-${Cls}">text</div>""">
type InlineMultiAttrHole = HtmlTypeProvider.Template<"""<div class="${A}-${B}">text</div>""">
type InlineMultiHole = HtmlTypeProvider.Template<"""<h1>${Title}</h1><p>${Title}</p>""">
type InlineHtmlHole = HtmlTypeProvider.Template<"<div>${Inner}</div>">
type InlineNoHoles = HtmlTypeProvider.Template<"<p>static</p>">
type InlineAttrHole = HtmlTypeProvider.Template<"""<div attr="${DynAttrs}">content</div>""">
type InlineCrossCtx = HtmlTypeProvider.Template<"""<div title="${X}">${X}</div>""">
type InlineOptimized = HtmlTypeProvider.Template<"<div>${Content}</div>", optimizePlainHtml=true>
type InlineOptimizedStatic = HtmlTypeProvider.Template<"""<header><nav><a href="/">Home</a></nav></header><main>${Body}</main>""", optimizePlainHtml=true>
type BasicFile = HtmlTypeProvider.Template<"templates/basic.html">
type VoidHoles = HtmlTypeProvider.Template<"templates/void-holes.html">
type AttrHoleFile = HtmlTypeProvider.Template<"templates/attr-hole.html">
type NestedFile = HtmlTypeProvider.Template<"templates/nested.html">
type MultiNested = HtmlTypeProvider.Template<"templates/multi-nested.html">

// rawText templates
type RawGreeting = HtmlTypeProvider.Template<"templates/greeting.txt", rawText=true>
type RawNoHoles = HtmlTypeProvider.Template<"templates/no-holes.txt", rawText=true>
type RawInline = HtmlTypeProvider.Template<"You are a ${Role} at ${Company}.", rawText=true>

// $$ escaping
type InlineEscapedHole = HtmlTypeProvider.Template<"<div>$${Content}</div>">
type InlineJsTemplate = HtmlTypeProvider.Template<"<div><script>const m = `Hi $${name}, $${user.name}`;</script><p>${Msg}</p></div>">
type InlineDollarThenHole = HtmlTypeProvider.Template<"<span>$$${Amount}</span>">
type InlineEscapedAttr = HtmlTypeProvider.Template<"""<div data-tpl="$${x}">text</div>""">
type InlinePlainDollars = HtmlTypeProvider.Template<"<p>cost: $$ or $$(sel) or $x</p>">
type InlineOptimizedEscape = HtmlTypeProvider.Template<"<script>const a = `$${x}`;</script>", optimizePlainHtml=true>
type RawEscape = HtmlTypeProvider.Template<"Literal $${X} and real ${Y}.", rawText=true>

// ============================================================
// Runtime unit tests
// ============================================================

let runtimeTests = testList "Runtime" [
    testCase "Node.Text encodes HTML entities" <| fun () ->
        let result = Node.Render(Node.Text "<b>hi</b>")
        Expect.equal result "&lt;b&gt;hi&lt;/b&gt;" ""

    testCase "Node.RawHtml passes through" <| fun () ->
        let result = Node.Render(Node.RawHtml "<b>hi</b>")
        Expect.equal result "<b>hi</b>" ""

    testCase "Node.Empty produces nothing" <| fun () ->
        let result = Node.Render(Node.Empty())
        Expect.equal result "" ""

    testCase "Node.Text with empty string" <| fun () ->
        let result = Node.Render(Node.Text "")
        Expect.equal result "" ""

    testCase "Node.Elt renders element with attrs and children" <| fun () ->
        let node = Node.Elt "div" [| Attr.Make "class" (box "foo") |] [| Node.Text "bar" |]
        let result = Node.Render node
        Expect.equal result """<div class="foo">bar</div>""" ""

    testCase "Node.Elt renders void element as HTML5" <| fun () ->
        let node = Node.Elt "br" [||] [||]
        let result = Node.Render node
        Expect.equal result "<br>" ""

    testCase "Node.Elt renders img void element with attrs" <| fun () ->
        let node = Node.Elt "img" [| Attr.Make "src" (box "a.png") |] [||]
        let result = Node.Render node
        Expect.equal result """<img src="a.png">""" ""

    testCase "Node.Elt void element is case-insensitive" <| fun () ->
        let node = Node.Elt "BR" [||] [||]
        let result = Node.Render node
        Expect.equal result "<BR>" ""

    testCase "Node.Fragment joins multiple nodes" <| fun () ->
        let node = Node.Fragment [| Node.Text "a"; Node.Text "b" |]
        let result = Node.Render node
        Expect.equal result "ab" ""

    testCase "Node.Fragment with empty sequence" <| fun () ->
        let result = Node.Render(Node.Fragment [||])
        Expect.equal result "" ""

    testCase "Attr.Empty produces nothing" <| fun () ->
        let node = Node.Elt "div" [| Attr.Empty() |] [||]
        let result = Node.Render node
        Expect.equal result "<div></div>" ""

    testCase "Attr.Attrs groups attributes" <| fun () ->
        let attrs = Attr.Attrs [| Attr.Make "a" (box "1"); Attr.Make "b" (box "2") |]
        let node = Node.Elt "div" [| attrs |] [||]
        let result = Node.Render node
        Expect.equal result """<div a="1" b="2"></div>""" ""

    testCase "Attr.Make encodes attribute values" <| fun () ->
        let node = Node.Elt "div" [| Attr.Make "title" (box """a"b""") |] [||]
        let result = Node.Render node
        Expect.equal result """<div title="a&quot;b"></div>""" ""

    testCase "Attr.Flag renders boolean attribute without value" <| fun () ->
        let node = Node.Elt "input" [| Attr.Flag "disabled" |] [||]
        let result = Node.Render node
        Expect.equal result "<input disabled>" ""

    testCase "Attr.Flag combined with Make" <| fun () ->
        let node = Node.Elt "input" [| Attr.Make "type" (box "text"); Attr.Flag "readonly" |] [||]
        let result = Node.Render node
        Expect.equal result """<input type="text" readonly>""" ""

    testCase "Attr.Make uses InvariantCulture for floats" <| fun () ->
        let node = Node.Elt "div" [| Attr.Make "data-val" (box 1.5) |] [||]
        let result = Node.Render node
        Expect.equal result """<div data-val="1.5"></div>""" ""

    testCase "Attr.Make with integer value" <| fun () ->
        let node = Node.Elt "div" [| Attr.Make "tabindex" (box 3) |] [||]
        let result = Node.Render node
        Expect.equal result """<div tabindex="3"></div>""" ""

    testCase "Attr.Make with boolean value" <| fun () ->
        let node = Node.Elt "div" [| Attr.Make "data-active" (box true) |] [||]
        let result = Node.Render node
        Expect.equal result """<div data-active="True"></div>""" ""

    testCase "Node.Text encodes XSS attempt" <| fun () ->
        let result = Node.Render(Node.Text """<script>alert('xss')</script>""")
        Expect.equal result "&lt;script&gt;alert(&#39;xss&#39;)&lt;/script&gt;" ""

    testCase "Node.Render with deeply nested elements" <| fun () ->
        let inner = Node.Elt "span" [||] [| Node.Text "deep" |]
        let mid = Node.Elt "p" [||] [| inner |]
        let outer = Node.Elt "div" [||] [| mid |]
        let result = Node.Render outer
        Expect.equal result "<div><p><span>deep</span></p></div>" ""
]

// ============================================================
// Type Provider tests: inline HTML
// ============================================================

let inlineTests = testList "Inline" [
    testCase "Inline template with Html hole renders exact output" <| fun () ->
        let result = InlineSimple().Content("hello").Render()
        Expect.equal result "<div>hello</div>" ""

    testCase "Inline template Elt returns composable Node" <| fun () ->
        let node = InlineSimple().Content("inner").Elt()
        let wrapper = Node.Elt "section" [||] [| node |]
        let result = Node.Render wrapper
        Expect.equal result "<section><div>inner</div></section>" ""

    testCase "Inline template with AttributeValue hole exact output" <| fun () ->
        let result = InlineAttr().Cls("my-class").Render()
        Expect.equal result """<div class="my-class">text</div>""" ""

    testCase "Inline template with mixed attr text exact output" <| fun () ->
        let result = InlineMixed().Cls("suffix").Render()
        Expect.equal result """<div class="prefix-suffix">text</div>""" ""

    testCase "Inline template with multiple holes in one attribute" <| fun () ->
        let result = InlineMultiAttrHole().A("foo").B("bar").Render()
        Expect.equal result """<div class="foo-bar">text</div>""" ""

    testCase "Inline template reuses same hole" <| fun () ->
        let result = InlineMultiHole().Title("Hi").Render()
        Expect.equal result "<h1>Hi</h1><p>Hi</p>" ""

    testCase "Inline template with Node value" <| fun () ->
        let inner = Node.Elt "b" [||] [| Node.Text "bold" |]
        let result = InlineHtmlHole().Inner(inner).Render()
        Expect.equal result "<div><b>bold</b></div>" ""

    testCase "Inline template Html hole with string encodes XSS" <| fun () ->
        let result = InlineSimple().Content("<script>alert(1)</script>").Render()
        Expect.equal result "<div>&lt;script&gt;alert(1)&lt;/script&gt;</div>" ""

    testCase "Inline template with no holes renders static content" <| fun () ->
        let result = InlineNoHoles().Render()
        Expect.equal result "<p>static</p>" ""

    testCase "Inline template with no holes Elt returns Node" <| fun () ->
        let node = InlineNoHoles().Elt()
        let result = Node.Render node
        Expect.equal result "<p>static</p>" ""

    testCase "Inline template with full Attr hole single attr" <| fun () ->
        let result = InlineAttrHole().DynAttrs(Attr.Make "class" (box "x")).Render()
        Expect.equal result """<div class="x">content</div>""" ""

    testCase "Inline template with full Attr hole multiple attrs" <| fun () ->
        let attrs = [Attr.Make "id" (box "myid"); Attr.Make "class" (box "cls")]
        let result = InlineAttrHole().DynAttrs(attrs).Render()
        Expect.equal result """<div id="myid" class="cls">content</div>""" ""

    testCase "Inline template with full Attr hole empty" <| fun () ->
        let result = InlineAttrHole().DynAttrs(Attr.Empty()).Render()
        Expect.equal result "<div>content</div>" ""

    testCase "Cross-context hole merges to String" <| fun () ->
        let result = InlineCrossCtx().X("val").Render()
        Expect.stringContains result "val</div>" ""
        Expect.stringContains result """title="val""" ""

    testCase "Optimized template produces same output" <| fun () ->
        let result = InlineOptimized().Content("hello").Render()
        Expect.equal result "<div>hello</div>" ""

    testCase "Optimized template with static and dynamic parts" <| fun () ->
        let result = InlineOptimizedStatic().Body("content").Render()
        Expect.stringContains result """<a href="/">Home</a>""" ""
        Expect.stringContains result "content</main>" ""

    testCase "Setting hole twice uses last value" <| fun () ->
        let result = InlineSimple().Content("first").Content("second").Render()
        Expect.equal result "<div>second</div>" ""

    testCase "Render can be called multiple times" <| fun () ->
        let tpl = InlineSimple().Content("x")
        let r1 = tpl.Render()
        let r2 = tpl.Render()
        Expect.equal r1 r2 ""

    testCase "AttributeValue hole accepts int" <| fun () ->
        let result = InlineAttr().Cls(42).Render()
        Expect.equal result """<div class="42">text</div>""" ""

    testCase "AttributeValue hole accepts float" <| fun () ->
        let result = InlineAttr().Cls(3.14).Render()
        Expect.equal result """<div class="3.14">text</div>""" ""

    testCase "AttributeValue hole accepts bool" <| fun () ->
        let result = InlineAttr().Cls(true).Render()
        Expect.equal result """<div class="True">text</div>""" ""
]

// ============================================================
// Type Provider tests: file-based
// ============================================================

let fileBasedTests = testList "File-based" [
    testCase "File template with multiple holes" <| fun () ->
        let result =
            BasicFile()
                .Title("My Page")
                .BodyClass("container")
                .Content("Main content")
                .Render()
        Expect.stringContains result "<title>My Page</title>" ""
        Expect.stringContains result "My Page</h1>" ""
        Expect.stringContains result "container" ""
        Expect.stringContains result "Main content" ""

    testCase "File template Elt returns Node" <| fun () ->
        let node =
            BasicFile()
                .Title("T")
                .BodyClass("c")
                .Content("X")
                .Elt()
        let result = Node.Render node
        Expect.stringContains result "<title>T</title>" ""

    testCase "Void elements with attribute holes" <| fun () ->
        let result =
            VoidHoles()
                .Val("hello")
                .ImgSrc("pic.jpg")
                .ImgAlt("a pic")
                .Render()
        Expect.stringContains result """value="hello""" ""
        Expect.stringContains result """src="pic.jpg""" ""
        Expect.stringContains result """alt="a pic""" ""
        Expect.isFalse (result.Contains("</input>")) "should not contain </input>"
        Expect.isFalse (result.Contains("</img>")) "should not contain </img>"

    testCase "File template with full Attr hole" <| fun () ->
        let result = AttrHoleFile().DynAttrs(Attr.Make "data-x" (box "1")).Render()
        Expect.stringContains result """data-x="1""" ""
        Expect.stringContains result "content" ""
]

// ============================================================
// Nested template tests
// ============================================================

let nestedTests = testList "Nested" [
    testCase "Nested template renders card" <| fun () ->
        let card = NestedFile.Card().CardTitle("Title1").CardBody("Body1").Elt()
        let result =
            NestedFile()
                .Heading("Hello")
                .Body(card)
                .Render()
        Expect.stringContains result "Hello</h1>" ""
        Expect.stringContains result "Title1</h2>" ""
        Expect.stringContains result "Body1</p>" ""

    testCase "Nested template multiple cards" <| fun () ->
        let cards = Node.Fragment [|
            NestedFile.Card().CardTitle("A").CardBody("1").Elt()
            NestedFile.Card().CardTitle("B").CardBody("2").Elt()
        |]
        let result =
            NestedFile()
                .Heading("Cards")
                .Body(cards)
                .Render()
        Expect.stringContains result "A</h2>" ""
        Expect.stringContains result "B</h2>" ""

    testCase "Nested template Render directly" <| fun () ->
        let result = NestedFile.Card().CardTitle("X").CardBody("Y").Render()
        Expect.stringContains result "X</h2>" ""
        Expect.stringContains result "Y</p>" ""
        Expect.stringContains result """class="card""" ""

    testCase "Multiple nested templates in one file" <| fun () ->
        let alert = MultiNested.Alert().Level("danger").AlertMsg("Fire!").Elt()
        let badge = MultiNested.Badge().BadgeText("new").Elt()
        let result =
            MultiNested()
                .Title(Node.Fragment [| alert; badge |])
                .Render()
        Expect.stringContains result "alert-danger" ""
        Expect.stringContains result "Fire!" ""
        Expect.stringContains result "badge" ""
        Expect.stringContains result "new" ""

    testCase "Multi-nested Alert renders independently" <| fun () ->
        let result = MultiNested.Alert().Level("info").AlertMsg("Note").Render()
        Expect.stringContains result "alert-info" ""
        Expect.stringContains result "Note" ""

    testCase "Multi-nested Badge renders independently" <| fun () ->
        let result = MultiNested.Badge().BadgeText("5").Render()
        Expect.stringContains result "5</span>" ""
]

// ============================================================
// rawText and runtime override tests
// ============================================================

let rawTextTests = testList "RawText" [
    testCase "rawText file template with holes" <| fun () ->
        let result = RawGreeting().Name("Alice").Place("Wonderland").Render()
        Expect.equal result "Hello Alice, welcome to Wonderland!" ""

    testCase "rawText file template Elt wraps in RawHtml" <| fun () ->
        let node = RawGreeting().Name("Bob").Place("NYC").Elt()
        let result = Node.Render node
        Expect.equal result "Hello Bob, welcome to NYC!" ""

    testCase "rawText with no holes renders static content" <| fun () ->
        let result = RawNoHoles().Render()
        Expect.equal result "This is a static prompt with no holes." ""

    testCase "rawText inline template with holes" <| fun () ->
        let result = RawInline().Role("Engineer").Company("Acme").Render()
        Expect.equal result "You are a Engineer at Acme." ""

    testCase "rawText setting hole twice uses last value" <| fun () ->
        let result = RawGreeting().Name("first").Name("second").Place("X").Render()
        Expect.equal result "Hello second, welcome to X!" ""

    testCase "rawText Render can be called multiple times" <| fun () ->
        let tpl = RawGreeting().Name("A").Place("B")
        let r1 = tpl.Render()
        let r2 = tpl.Render()
        Expect.equal r1 r2 ""

    // --- Runtime override tests ---

    testCase "Runtime override renders with new template" <| fun () ->
        let overrideTemplate = "Greetings ${Name}! You are in ${Place}."
        let result = RawGreeting(overrideTemplate).Name("Alice").Place("Wonderland").Render()
        Expect.equal result "Greetings Alice! You are in Wonderland." ""

    testCase "Runtime override preserves typed API" <| fun () ->
        let overrideTemplate = "${Place}: ${Name} arrived."
        let result = RawGreeting(overrideTemplate).Name("Bob").Place("NYC").Render()
        Expect.equal result "NYC: Bob arrived." ""

    testCase "Runtime override Elt also uses override" <| fun () ->
        let overrideTemplate = "${Name}@${Place}"
        let node = RawGreeting(overrideTemplate).Name("a").Place("b").Elt()
        let result = Node.Render node
        Expect.equal result "a@b" ""

    testCase "Runtime override with missing hole throws" <| fun () ->
        Expect.throwsT<System.ArgumentException> (fun () ->
            RawGreeting("Only ${Name} here.") |> ignore
        ) "Should throw when holes don't match"

    testCase "Runtime override with extra hole throws" <| fun () ->
        Expect.throwsT<System.ArgumentException> (fun () ->
            RawGreeting("${Name} ${Place} ${Extra}") |> ignore
        ) "Should throw when extra holes present"

    testCase "Runtime override with no holes on holed template throws" <| fun () ->
        Expect.throwsT<System.ArgumentException> (fun () ->
            RawGreeting("No holes at all") |> ignore
        ) "Should throw when no holes in override"

    testCase "Default ctor uses compile-time template" <| fun () ->
        let result = RawGreeting().Name("X").Place("Y").Render()
        Expect.equal result "Hello X, welcome to Y!" ""
        // Verify it's the file content, not some default
        Expect.stringContains result "Hello" ""
        Expect.stringContains result "welcome to" ""
]

// ============================================================
// $$ escaping tests
// ============================================================

let escapeTests = testList "Escaping" [
    testCase "Escaped hole renders literally and creates no hole" <| fun () ->
        let result = InlineEscapedHole().Render()
        Expect.equal result "<div>${Content}</div>" ""

    testCase "JS template literals survive via $$ escape" <| fun () ->
        let result = InlineJsTemplate().Msg("hi").Render()
        Expect.stringContains result "const m = `Hi ${name}, ${user.name}`;" ""
        Expect.stringContains result "<p>hi</p>" ""

    testCase "Literal dollar before a real hole ($$$)" <| fun () ->
        let result = InlineDollarThenHole().Amount("5").Render()
        Expect.equal result "<span>$5</span>" ""

    testCase "Escape works in attribute values" <| fun () ->
        let result = InlineEscapedAttr().Render()
        Expect.equal result """<div data-tpl="${x}">text</div>""" ""

    testCase "Dollars not before a brace are untouched" <| fun () ->
        let result = InlinePlainDollars().Render()
        Expect.equal result "<p>cost: $$ or $$(sel) or $x</p>" ""

    testCase "Escape is unescaped in optimized plain HTML" <| fun () ->
        let result = InlineOptimizedEscape().Render()
        Expect.stringContains result "const a = `${x}`;" ""

    testCase "rawText escape renders literal hole, real hole still works" <| fun () ->
        let result = RawEscape().Y("value").Render()
        Expect.equal result "Literal ${X} and real value." ""

    testCase "Runtime override with escaped hole" <| fun () ->
        let result = RawGreeting("$${literal} ${Name} at ${Place}").Name("A").Place("B").Render()
        Expect.equal result "${literal} A at B" ""

    testCase "ExtractHoleNames skips escaped holes" <| fun () ->
        let holes = TemplateRuntime.ExtractHoleNames "$${a} ${b} $$${c}"
        Expect.equal holes [| "b"; "c" |] ""

    testCase "RenderRawText collapses escapes" <| fun () ->
        let result = TemplateRuntime.RenderRawText "$${x} ${A} $$$ $" [| "A" |] [| box "v" |]
        Expect.equal result "${x} v $$$ $" ""

    testCase "Runtime tokens match the regex they replace" <| fun () ->
        // The runtime scans by hand (zero03 has no Regex); this is the regex
        // it must agree with, tried on random strings of the characters that matter.
        let re =
            System.Text.RegularExpressions.Regex(@"\$\$(?=\$*\{)|\$\{(\w+)\}")
        let viaRegex (t: string) (names: string[]) (values: obj[]) =
            re.Replace(t, fun m ->
                if m.Value = "$$" then "$"
                else
                    match Array.tryFindIndex ((=) m.Groups.[1].Value) names with
                    | Some i -> string values.[i]
                    | None -> m.Value)
        let alphabet = "$${}}a_1 é-́"
        let random = System.Random(1234)
        for _ in 1 .. 20000 do
            let t =
                System.String(Array.init (random.Next(12)) (fun _ ->
                    alphabet.[random.Next(alphabet.Length)]))
            let expectedNames =
                [| for m in re.Matches(t) do
                     if m.Value <> "$$" then m.Groups.[1].Value |]
                |> Array.distinct
            let names = TemplateRuntime.ExtractHoleNames t
            Expect.equal names expectedNames t
            let values = names |> Array.map (fun n -> box ("<" + n + ">"))
            Expect.equal
                (TemplateRuntime.RenderRawText t names values)
                (viaRegex t names values) t
]

[<Tests>]
let allTests = testList "All" [
    runtimeTests
    inlineTests
    fileBasedTests
    nestedTests
    rawTextTests
    escapeTests
]

[<EntryPoint>]
let main args = runTestsInAssemblyWithCLIArgs [] args
