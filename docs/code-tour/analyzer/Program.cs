// Reads every script under Assets/_Game/Scripts with the real C# compiler (Roslyn) and writes
// one JSON file: files, types, members, who calls whom, who raises and hears which event.
// Usage: Analyzer <projectRoot> <responseFile> <out.json>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class Program
{
    static readonly SymbolDisplayFormat TypeFmt = new SymbolDisplayFormat(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes |
                              SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    static string root;
    static string scriptsDir;
    static Compilation compilation;
    static readonly HashSet<SyntaxTree> ours = new HashSet<SyntaxTree>();

    static int Main(string[] args)
    {
        root = Path.GetFullPath(args[0]);
        var rsp = Path.GetFullPath(args[1]);
        var outPath = args[2];
        scriptsDir = Path.Combine(root, "Assets", "_Game", "Scripts");

        var defines = new List<string>();
        var refs = new List<MetadataReference>();
        var missing = new List<string>();
        foreach (var raw in File.ReadAllLines(rsp))
        {
            var line = raw.Trim();
            if (line.StartsWith("-define:")) defines.Add(line.Substring(8));
            else if (line.StartsWith("-r:"))
            {
                var p = line.Substring(3).Trim('"');
                // Our own assembly is compiled from source here, not referenced.
                if (p.Contains("Assembly-CSharp.ref.dll") || p.Contains("Assembly-CSharp.dll")) continue;
                if (!Path.IsPathRooted(p)) p = Path.Combine(root, p);
                if (File.Exists(p)) refs.Add(MetadataReference.CreateFromFile(p));
                else missing.Add(p);
            }
        }

        var parse = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: defines);
        // The references come from the editor's build, which leaves out phone-only code. A file that has
        // some is read the way the phone build reads it, so that those methods are listed too.
        var onPhone = parse.WithPreprocessorSymbols(defines.Where(d => d != "UNITY_EDITOR" && !d.StartsWith("UNITY_EDITOR_")));
        var trees = new List<SyntaxTree>();
        foreach (var f in Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            var text = File.ReadAllText(f);
            var t = CSharpSyntaxTree.ParseText(text, text.Contains("!UNITY_EDITOR") ? onPhone : parse, f);
            trees.Add(t);
            ours.Add(t);
        }

        compilation = CSharpCompilation.Create("Analysis", trees, refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));

        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Console.WriteLine($"trees={trees.Count} refs={refs.Count} missingRefs={missing.Count} errors={errors.Count}");
        foreach (var e in errors.Take(15)) Console.WriteLine("  " + e);

        var files = new List<object>();
        var types = new Dictionary<string, TypeInfoX>();
        var members = new Dictionary<string, MemberInfoX>();

        // Pass 1: declarations.
        foreach (var tree in trees)
        {
            var model = compilation.GetSemanticModel(tree);
            var rootNode = tree.GetCompilationUnitRoot();
            var rel = Rel(tree.FilePath);
            var fileTypes = new List<string>();

            foreach (var decl in rootNode.DescendantNodes().Where(n => n is BaseTypeDeclarationSyntax || n is DelegateDeclarationSyntax))
            {
                var sym = model.GetDeclaredSymbol(decl) as INamedTypeSymbol;
                if (sym == null) continue;
                var id = TypeId(sym);
                if (!types.TryGetValue(id, out var ti))
                {
                    ti = new TypeInfoX
                    {
                        id = id,
                        name = sym.Name,
                        display = sym.ToDisplayString(TypeFmt),
                        ns = sym.ContainingNamespace?.ToDisplayString() ?? "",
                        kind = sym.TypeKind.ToString().ToLowerInvariant(),
                        modifiers = Modifiers(decl),
                        nestedIn = sym.ContainingType != null ? TypeId(sym.ContainingType) : null,
                        file = rel,
                        line = LineOf(decl),
                        endLine = EndLineOf(decl),
                        doc = Doc(decl),
                        isMono = InheritsFrom(sym, "MonoBehaviour"),
                        isScriptable = InheritsFrom(sym, "ScriptableObject"),
                        baseName = sym.BaseType != null && sym.BaseType.SpecialType == SpecialType.None && sym.TypeKind == TypeKind.Class ? sym.BaseType.ToDisplayString(TypeFmt) : null,
                        baseId = sym.BaseType != null && IsOurs(sym.BaseType) ? TypeId(sym.BaseType) : null,
                        interfaces = sym.Interfaces.Select(i => i.ToDisplayString(TypeFmt)).ToList(),
                        interfaceIds = sym.Interfaces.Where(IsOurs).Select(TypeId).ToList(),
                    };
                    types[id] = ti;
                }
                else if (Path.GetFileNameWithoutExtension(rel) == sym.Name)
                {
                    // A class split over files is at home in the one named after it (GuardBase.cs, not GuardBase.Animation.cs).
                    ti.partialFiles.Add(ti.file);
                    ti.file = rel;
                    ti.line = LineOf(decl);
                    ti.endLine = EndLineOf(decl);
                    var here = Doc(decl);
                    if (!string.IsNullOrEmpty(here)) ti.doc = here;
                }
                else ti.partialFiles.Add(rel);
                fileTypes.Add(id);

                if (decl is EnumDeclarationSyntax en)
                {
                    foreach (var v in en.Members)
                        ti.fields.Add(new FieldX { name = v.Identifier.Text, type = "", kind = "enum", line = LineOf(v), doc = Doc(v), initializer = v.EqualsValue?.Value.ToString() });
                    continue;
                }
                if (decl is DelegateDeclarationSyntax dd)
                {
                    ti.signature = OneLine(dd.ToString());
                    continue;
                }

                var type = (TypeDeclarationSyntax)decl;
                if (type is RecordDeclarationSyntax rec && rec.ParameterList != null)
                    foreach (var p in rec.ParameterList.Parameters)
                        ti.fields.Add(new FieldX { name = p.Identifier.Text, type = p.Type?.ToString(), kind = "record", line = LineOf(p), doc = "" });

                foreach (var m in type.Members)
                {
                    switch (m)
                    {
                        case FieldDeclarationSyntax fd:
                            foreach (var v in fd.Declaration.Variables)
                                ti.fields.Add(new FieldX
                                {
                                    name = v.Identifier.Text,
                                    type = fd.Declaration.Type.ToString(),
                                    kind = fd.Modifiers.Any(SyntaxKind.ConstKeyword) ? "const" : fd.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static" : "field",
                                    modifiers = fd.Modifiers.ToString(),
                                    attrs = Attrs(fd.AttributeLists),
                                    line = LineOf(v),
                                    doc = Doc(fd),
                                    initializer = v.Initializer != null ? Clip(OneLine(v.Initializer.Value.ToString()), 90) : null
                                });
                            break;
                        case EventFieldDeclarationSyntax ef:
                            foreach (var v in ef.Declaration.Variables)
                            {
                                var es = model.GetDeclaredSymbol(v) as IEventSymbol;
                                ti.events.Add(new FieldX { name = v.Identifier.Text, type = ef.Declaration.Type.ToString(), kind = "event", modifiers = ef.Modifiers.ToString(), line = LineOf(v), doc = Doc(ef), id = es != null ? EventId(es) : null });
                            }
                            break;
                        case EventDeclarationSyntax ed:
                            {
                                var es = model.GetDeclaredSymbol(ed) as IEventSymbol;
                                ti.events.Add(new FieldX { name = ed.Identifier.Text, type = ed.Type.ToString(), kind = "event", modifiers = ed.Modifiers.ToString(), line = LineOf(ed), doc = Doc(ed), id = es != null ? EventId(es) : null });
                            }
                            break;
                        case PropertyDeclarationSyntax pd when !HasBody(pd):
                            ti.fields.Add(new FieldX { name = pd.Identifier.Text, type = pd.Type.ToString(), kind = "property", modifiers = pd.Modifiers.ToString(), line = LineOf(pd), doc = Doc(pd), initializer = pd.Initializer != null ? Clip(OneLine(pd.Initializer.Value.ToString()), 90) : null, accessors = pd.AccessorList != null ? OneLine(pd.AccessorList.ToString()) : null });
                            break;
                    }
                }

                foreach (var m in type.Members)
                {
                    ISymbol ms = null;
                    string kind = null;
                    switch (m)
                    {
                        case MethodDeclarationSyntax md: ms = model.GetDeclaredSymbol(md); kind = "method"; break;
                        case ConstructorDeclarationSyntax cd: ms = model.GetDeclaredSymbol(cd); kind = "constructor"; break;
                        case OperatorDeclarationSyntax od: ms = model.GetDeclaredSymbol(od); kind = "operator"; break;
                        case ConversionOperatorDeclarationSyntax cv: ms = model.GetDeclaredSymbol(cv); kind = "operator"; break;
                        case DestructorDeclarationSyntax de: ms = model.GetDeclaredSymbol(de); kind = "destructor"; break;
                        case PropertyDeclarationSyntax pd when HasBody(pd): ms = model.GetDeclaredSymbol(pd); kind = "property"; break;
                        case IndexerDeclarationSyntax ix: ms = model.GetDeclaredSymbol(ix); kind = "property"; break;
                    }
                    if (ms == null) continue;
                    var mi = MakeMember(ms, m, kind, id, rel);
                    if (members.ContainsKey(mi.id)) mi.id += "#" + mi.line;
                    members[mi.id] = mi;
                    ti.members.Add(mi.id);

                    foreach (var lf in m.DescendantNodes().OfType<LocalFunctionStatementSyntax>())
                    {
                        var ls = model.GetDeclaredSymbol(lf);
                        if (ls == null) continue;
                        var li = MakeMember(ls, lf, "local", id, rel);
                        li.parent = mi.id;
                        if (members.ContainsKey(li.id)) li.id += "#" + li.line;
                        members[li.id] = li;
                        ti.members.Add(li.id);
                    }
                }
            }

            var header = string.Join("\n", rootNode.GetLeadingTrivia().ToString().Split('\n').Select(CommentText).Where(s => s.Length > 0));
            var text = File.ReadAllText(tree.FilePath);
            files.Add(new
            {
                path = rel,
                lines = text.Count(c => c == '\n') + 1,
                types = fileTypes,
                header
            });
        }

        // Pass 2: what every member body touches.
        foreach (var tree in trees)
        {
            var model = compilation.GetSemanticModel(tree);
            var rootNode = tree.GetCompilationUnitRoot();

            foreach (var decl in rootNode.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                var sym = model.GetDeclaredSymbol(decl) as INamedTypeSymbol;
                if (sym == null) continue;
                var ti = types[TypeId(sym)];

                // Every one of our types that this type mentions anywhere (not counting nested types' bodies).
                foreach (var node in decl.DescendantNodes(n => n == decl || !(n is BaseTypeDeclarationSyntax)).OfType<SimpleNameSyntax>())
                {
                    var s = model.GetSymbolInfo(node).Symbol;
                    if (s == null) continue;
                    var owner = s as INamedTypeSymbol ?? s.ContainingType;
                    if (s is ILocalSymbol || s is IParameterSymbol || s is IRangeVariableSymbol) continue;
                    if (owner == null || !IsOurs(owner)) continue;
                    var oid = TypeId(owner);
                    if (oid == ti.id) continue;
                    ti.deps[oid] = ti.deps.TryGetValue(oid, out var c) ? c + 1 : 1;
                }

                // Field initialisers can build things too (lists of cards, weapons and so on).
                foreach (var fd in decl.Members.Where(m => m is FieldDeclarationSyntax || m is PropertyDeclarationSyntax pdx && !HasBody(pdx)))
                {
                    foreach (var oc in fd.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>())
                    {
                        var s = model.GetSymbolInfo(oc).Symbol as IMethodSymbol;
                        if (s != null && IsOurs(s.ContainingType)) ti.builds.Add(TypeId(s.ContainingType));
                    }
                }
            }
        }

        foreach (var mi in members.Values.ToList())
            Walk(mi, members, types);

        var json = JsonSerializer.Serialize(new
        {
            files,
            types = types.Values.OrderBy(t => t.file, StringComparer.Ordinal).ThenBy(t => t.line).ToList(),
            members = members.Values.OrderBy(m => m.file, StringComparer.Ordinal).ThenBy(m => m.line).ToList()
        }, new JsonSerializerOptions { IncludeFields = true, WriteIndented = false });
        File.WriteAllText(outPath, json);
        Console.WriteLine($"types={types.Count} members={members.Count} -> {outPath}");
        return 0;
    }

    // ----------------------------------------------------------------------------------------

    sealed class TypeInfoX
    {
        public string id, name, display, ns, kind, modifiers, nestedIn, file, doc, baseName, baseId, signature;
        public int line, endLine;
        public bool isMono, isScriptable;
        public List<string> interfaces = new List<string>(), interfaceIds = new List<string>(), members = new List<string>(), partialFiles = new List<string>();
        public List<FieldX> fields = new List<FieldX>(), events = new List<FieldX>();
        public Dictionary<string, int> deps = new Dictionary<string, int>();
        public HashSet<string> builds = new HashSet<string>();
    }

    sealed class FieldX
    {
        public string name, type, kind, modifiers, attrs, doc, initializer, accessors, id;
        public int line;
    }

    sealed class MemberInfoX
    {
        public string id, type, name, kind, signature, file, doc, source, parent, overrides_, returns;
        public int line, endLine;
        public bool isStatic, isUnityMessage, isCoroutine, isAbstract, isVirtual, isOverride;
        public string access;
        public string menu;
        public List<string> implements_ = new List<string>();
        public List<string> calls = new List<string>(), refs = new List<string>(), props = new List<string>(),
            raises = new List<string>(), subscribes = new List<string>(), unsubscribes = new List<string>(),
            creates = new List<string>(), externals = new List<string>();
        [System.Text.Json.Serialization.JsonIgnore] public SyntaxNode node;
    }

    static readonly HashSet<string> UnityMessages = new HashSet<string>(new[]
    {
        "Awake","Start","Update","LateUpdate","FixedUpdate","OnEnable","OnDisable","OnDestroy","Reset","OnValidate",
        "OnTriggerEnter","OnTriggerExit","OnTriggerStay","OnCollisionEnter","OnCollisionExit","OnCollisionStay",
        "OnApplicationPause","OnApplicationFocus","OnApplicationQuit","OnGUI","OnDrawGizmos","OnDrawGizmosSelected",
        "OnRectTransformDimensionsChange","OnTransformParentChanged","OnParticleSystemStopped","OnBecameVisible","OnBecameInvisible",
        "OnAnimatorMove","OnAnimatorIK","OnPreRender","OnPostRender","OnRenderObject"
    });
    static readonly HashSet<string> EventSystemMessages = new HashSet<string>(new[]
    {
        "OnPointerDown","OnPointerUp","OnPointerClick","OnDrag","OnBeginDrag","OnEndDrag","OnPointerEnter","OnPointerExit",
        "OnSelect","OnDeselect","OnSubmit","OnInitializePotentialDrag","OnDrop","OnScroll"
    });

    static MemberInfoX MakeMember(ISymbol ms, SyntaxNode node, string kind, string typeId, string rel)
    {
        var mi = new MemberInfoX
        {
            id = MemberId(ms),
            type = typeId,
            name = ms is IMethodSymbol mm && mm.MethodKind == MethodKind.Constructor ? ms.ContainingType.Name : ms.Name,
            kind = kind,
            file = rel,
            line = LineOf(node),
            endLine = EndLineOf(node),
            doc = Doc(node),
            source = Dedent(node),
            signature = Signature(node),
            isStatic = ms.IsStatic,
            isAbstract = ms.IsAbstract,
            isVirtual = ms.IsVirtual,
            isOverride = ms.IsOverride,
            access = ms.DeclaredAccessibility.ToString().ToLowerInvariant(),
            node = node
        };

        var owner = ms.ContainingType;
        if (ms is IMethodSymbol m)
        {
            mi.returns = m.ReturnType.ToDisplayString(TypeFmt);
            mi.isCoroutine = m.ReturnType.Name == "IEnumerator";
            if (m.OverriddenMethod != null && IsOurs(m.OverriddenMethod.ContainingType)) mi.overrides_ = MemberId(m.OverriddenMethod.OriginalDefinition);
            else if (m.OverriddenMethod != null) mi.overrides_ = "external:" + m.OverriddenMethod.ContainingType.Name + "." + m.Name;
            if (kind == "method")
            {
                var unity = InheritsFrom(owner, "MonoBehaviour") || InheritsFrom(owner, "ScriptableObject");
                if (unity && UnityMessages.Contains(ms.Name) && m.Parameters.Length <= 1) mi.isUnityMessage = true;
                if (EventSystemMessages.Contains(ms.Name) && m.Parameters.Length == 1 && m.Parameters[0].Type.Name.EndsWith("EventData")) mi.isUnityMessage = true;
            }
            foreach (var a in m.GetAttributes())
            {
                var n = a.AttributeClass?.Name ?? "";
                if (n == "MenuItem" || n == "MenuItemAttribute") mi.menu = a.ConstructorArguments.Length > 0 ? a.ConstructorArguments[0].Value as string : null;
                if (n.StartsWith("RuntimeInitializeOnLoad") || n.StartsWith("InitializeOnLoad")) mi.isUnityMessage = true;
            }
        }
        if (ms is IPropertySymbol ps)
        {
            mi.returns = ps.Type.ToDisplayString(TypeFmt);
            if (ps.OverriddenProperty != null && IsOurs(ps.OverriddenProperty.ContainingType)) mi.overrides_ = MemberId(ps.OverriddenProperty.OriginalDefinition);
        }

        // Which of our interface members this one fulfils.
        if (owner != null && kind != "local")
        {
            foreach (var iface in owner.AllInterfaces.Where(IsOurs))
                foreach (var im in iface.GetMembers())
                {
                    var impl = owner.FindImplementationForInterfaceMember(im);
                    if (SymbolEqualityComparer.Default.Equals(impl, ms)) mi.implements_.Add(MemberId(im));
                }
        }
        return mi;
    }

    static void Walk(MemberInfoX mi, Dictionary<string, MemberInfoX> members, Dictionary<string, TypeInfoX> types)
    {
        var node = mi.node;
        var model = compilation.GetSemanticModel(node.SyntaxTree);
        var calls = new HashSet<string>(); var refs = new HashSet<string>(); var props = new HashSet<string>();
        var raises = new HashSet<string>(); var subs = new HashSet<string>(); var unsubs = new HashSet<string>();
        var creates = new HashSet<string>(); var externals = new HashSet<string>();

        // A local function's body belongs to the local function, not to the method around it.
        foreach (var n in node.DescendantNodes(x => x == node || !(x is LocalFunctionStatementSyntax)))
        {
            if (n is AssignmentExpressionSyntax asg && (asg.IsKind(SyntaxKind.AddAssignmentExpression) || asg.IsKind(SyntaxKind.SubtractAssignmentExpression)))
            {
                if (model.GetSymbolInfo(asg.Left).Symbol is IEventSymbol ev)
                {
                    var key = IsOurs(ev.ContainingType) ? EventId(ev) : "external:" + ev.ContainingType.Name + "." + ev.Name;
                    (asg.IsKind(SyntaxKind.AddAssignmentExpression) ? subs : unsubs).Add(key);
                }
            }

            if (n is BaseObjectCreationExpressionSyntax oc)
            {
                var s = model.GetSymbolInfo(oc).Symbol as IMethodSymbol;
                if (s != null && IsOurs(s.ContainingType))
                {
                    creates.Add(TypeId(s.ContainingType));
                    var cid = MemberId(s.OriginalDefinition);
                    if (members.ContainsKey(cid)) calls.Add(cid);
                }
            }

            if (n is ConstructorInitializerSyntax ci)
            {
                var s = model.GetSymbolInfo(ci).Symbol as IMethodSymbol;
                if (s != null && members.ContainsKey(MemberId(s.OriginalDefinition))) calls.Add(MemberId(s.OriginalDefinition));
            }

            if (n is InvocationExpressionSyntax inv)
            {
                var info = model.GetSymbolInfo(inv);
                var s = info.Symbol as IMethodSymbol ?? info.CandidateSymbols.FirstOrDefault() as IMethodSymbol;
                if (s != null)
                {
                    if (s.MethodKind == MethodKind.ReducedExtension) s = s.ReducedFrom;
                    if (s.MethodKind == MethodKind.LocalFunction)
                    {
                        var lid = MemberId(s);
                        if (members.ContainsKey(lid)) calls.Add(lid);
                    }
                    else if (IsOurs(s.ContainingType))
                    {
                        var id = MemberId(s.OriginalDefinition);
                        if (members.ContainsKey(id)) calls.Add(id);
                    }
                    else if (s.Name != "nameof")
                    {
                        externals.Add(s.ContainingType.Name + "." + s.Name);
                    }
                }

                // Raising one of our events: Name?.Invoke(...), Name.Invoke(...) or Name(...)
                IEventSymbol raised = null;
                if (inv.Expression is MemberBindingExpressionSyntax mb && mb.Name.Identifier.Text == "Invoke" && inv.Parent is ConditionalAccessExpressionSyntax ca)
                    raised = model.GetSymbolInfo(ca.Expression).Symbol as IEventSymbol;
                else if (inv.Expression is MemberAccessExpressionSyntax ma && ma.Name.Identifier.Text == "Invoke")
                    raised = model.GetSymbolInfo(ma.Expression).Symbol as IEventSymbol;
                else
                    raised = model.GetSymbolInfo(inv.Expression).Symbol as IEventSymbol;
                if (raised != null && IsOurs(raised.ContainingType)) raises.Add(EventId(raised));
            }

            if (n is SimpleNameSyntax name)
            {
                var info = model.GetSymbolInfo(name);
                var s = info.Symbol ?? (info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] : null);
                if (s is IMethodSymbol ms)
                {
                    // A method named but not called here: handed over as a callback.
                    var p = name.Parent;
                    var called = p is InvocationExpressionSyntax ie && ie.Expression == name
                        || p is MemberAccessExpressionSyntax mae && mae.Name == name && mae.Parent is InvocationExpressionSyntax ie2 && ie2.Expression == mae
                        || p is MemberBindingExpressionSyntax mbe && mbe.Parent is InvocationExpressionSyntax;
                    if (!called)
                    {
                        var isLocal = ms.MethodKind == MethodKind.LocalFunction;
                        if (isLocal || IsOurs(ms.ContainingType))
                        {
                            var id = MemberId(isLocal ? ms : ms.OriginalDefinition);
                            if (members.ContainsKey(id)) refs.Add(id);
                        }
                    }
                }
                else if (s is IPropertySymbol ps && IsOurs(ps.ContainingType))
                {
                    var id = MemberId(ps.OriginalDefinition);
                    if (members.ContainsKey(id) && id != mi.id) props.Add(id);
                }
            }
        }

        calls.Remove(mi.id); // recursion is obvious from the code
        refs.ExceptWith(calls);
        mi.calls = calls.OrderBy(x => x).ToList();
        mi.refs = refs.OrderBy(x => x).ToList();
        mi.props = props.OrderBy(x => x).ToList();
        mi.raises = raises.OrderBy(x => x).ToList();
        mi.subscribes = subs.OrderBy(x => x).ToList();
        mi.unsubscribes = unsubs.OrderBy(x => x).ToList();
        mi.creates = creates.OrderBy(x => x).ToList();
        mi.externals = externals.OrderBy(x => x).ToList();
    }

    static bool IsOurs(ITypeSymbol t)
    {
        if (t == null) return false;
        return t.OriginalDefinition.DeclaringSyntaxReferences.Any(r => ours.Contains(r.SyntaxTree));
    }

    static string TypeId(ITypeSymbol t)
    {
        var parts = new List<string>();
        var x = t.OriginalDefinition;
        while (x != null) { parts.Insert(0, x.Name + (x is INamedTypeSymbol nt && nt.Arity > 0 ? "`" + nt.Arity : "")); x = x.ContainingType; }
        var ns = t.ContainingNamespace != null && !t.ContainingNamespace.IsGlobalNamespace ? t.ContainingNamespace.ToDisplayString() : "";
        return (ns.Length > 0 ? ns.Replace("ShadowStrike.", "") + "." : "") + string.Join(".", parts);
    }

    static string MemberId(ISymbol s)
    {
        if (s is IMethodSymbol m)
        {
            var ps = "(" + string.Join(",", m.Parameters.Select(p => (p.RefKind == RefKind.None ? "" : p.RefKind.ToString().ToLowerInvariant() + " ") + p.Type.ToDisplayString(TypeFmt))) + ")";
            if (m.MethodKind == MethodKind.LocalFunction)
            {
                var outer = m.ContainingSymbol;
                while (outer is IMethodSymbol om && (om.MethodKind == MethodKind.LocalFunction || om.MethodKind == MethodKind.AnonymousFunction)) outer = outer.ContainingSymbol;
                return MemberId(outer) + "/" + m.Name + ps;
            }
            var name = m.MethodKind == MethodKind.Constructor ? "#ctor" : m.MethodKind == MethodKind.StaticConstructor ? "#cctor" : m.Name;
            if (m.MethodKind == MethodKind.PropertyGet || m.MethodKind == MethodKind.PropertySet) return MemberId(m.AssociatedSymbol);
            return TypeId(m.ContainingType) + "::" + name + (m.Arity > 0 ? "`" + m.Arity : "") + ps;
        }
        if (s is IPropertySymbol p2) return TypeId(p2.ContainingType) + "::" + p2.Name;
        return TypeId(s.ContainingType) + "::" + s.Name;
    }

    static string EventId(IEventSymbol e) => TypeId(e.ContainingType) + "::" + e.Name;

    static bool InheritsFrom(ITypeSymbol t, string name)
    {
        for (var b = t?.BaseType; b != null; b = b.BaseType)
            if (b.Name == name) return true;
        return false;
    }

    static string Rel(string path) => Path.GetRelativePath(scriptsDir, path).Replace('\\', '/');
    static int LineOf(SyntaxNode n) => n.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    static int EndLineOf(SyntaxNode n) => n.GetLocation().GetLineSpan().EndLinePosition.Line + 1;
    static string OneLine(string s) => Regex.Replace(s, @"\s+", " ").Trim();
    static string Clip(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";

    static bool HasBody(PropertyDeclarationSyntax p) =>
        p.ExpressionBody != null || p.AccessorList != null && p.AccessorList.Accessors.Any(a => a.Body != null || a.ExpressionBody != null);

    static string Attrs(SyntaxList<AttributeListSyntax> lists) =>
        OneLine(string.Join(" ", lists.Select(l => l.ToString())));

    static string Modifiers(SyntaxNode n) => n is MemberDeclarationSyntax m ? m.Modifiers.ToString() : "";

    static string Signature(SyntaxNode n)
    {
        string s;
        switch (n)
        {
            case BaseMethodDeclarationSyntax m:
                {
                    var end = m.Body?.SpanStart ?? m.ExpressionBody?.SpanStart ?? m.Span.End;
                    var start = m.Modifiers.Count > 0 ? m.Modifiers[0].SpanStart : m switch
                    {
                        MethodDeclarationSyntax md => md.ReturnType.SpanStart,
                        ConstructorDeclarationSyntax cd => cd.Identifier.SpanStart,
                        _ => m.SpanStart
                    };
                    s = m.SyntaxTree.GetText().ToString(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(start, end));
                    break;
                }
            case PropertyDeclarationSyntax p: s = p.Modifiers + " " + p.Type + " " + p.Identifier.Text; break;
            case IndexerDeclarationSyntax ix: s = ix.Modifiers + " " + ix.Type + " this" + ix.ParameterList; break;
            case LocalFunctionStatementSyntax l: s = (l.Modifiers.ToString() + " " + l.ReturnType + " " + l.Identifier.Text + l.ParameterList).Trim(); break;
            default: s = n.ToString().Split('\n')[0]; break;
        }
        return OneLine(s).TrimEnd('{', ' ', ';', '=', '>');
    }

    static string Dedent(SyntaxNode n)
    {
        var text = n.SyntaxTree.GetText();
        var first = text.Lines.GetLineFromPosition(n.SpanStart);
        var s = text.ToString(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(first.Start, n.Span.End));
        var lines = s.Replace("\r", "").Split('\n');
        var indent = lines.Where(l => l.Trim().Length > 0).Select(l => l.Length - l.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join("\n", lines.Select(l => l.Length >= indent ? l.Substring(indent) : l.TrimStart()));
    }

    static string CommentText(string line)
    {
        var t = line.Trim();
        if (t.StartsWith("///")) t = t.Substring(3);
        else if (t.StartsWith("//")) t = t.Substring(2);
        else if (t.StartsWith("/*")) t = t.Substring(2).Replace("*/", "");
        else if (t.StartsWith("*")) t = t.TrimStart('*').Replace("*/", "");
        else return "";
        t = Regex.Replace(t, @"<see\s+(?:cref|langword)\s*=\s*""(?:[A-Z]:)?([^""]+)""\s*/>", "$1");
        t = Regex.Replace(t, @"<paramref\s+name\s*=\s*""([^""]+)""\s*/>", "$1");
        t = Regex.Replace(t, @"</?[a-zA-Z][^>]*>", "");
        return t.Trim();
    }

    static string Doc(SyntaxNode n)
    {
        var lines = new List<string>();
        foreach (var tr in n.GetLeadingTrivia())
        {
            if (tr.IsKind(SyntaxKind.SingleLineCommentTrivia) || tr.IsKind(SyntaxKind.MultiLineCommentTrivia))
                lines.AddRange(tr.ToString().Split('\n').Select(CommentText));
            else if (tr.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || tr.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                lines.AddRange(tr.ToFullString().Split('\n').Select(CommentText));
        }
        return string.Join(" ", lines.Where(l => l.Length > 0)).Trim();
    }
}
