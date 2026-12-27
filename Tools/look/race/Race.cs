// What a layer's Upload (main thread) and a higher tier's Prepare (worker thread, now running at the same time) both touch.
using System; using System.Collections.Generic; using System.IO; using System.Linq;
using Microsoft.CodeAnalysis; using Microsoft.CodeAnalysis.CSharp; using Microsoft.CodeAnalysis.CSharp.Syntax;
static class Race
{
    sealed class Info { public HashSet<IMethodSymbol> Calls = new(SymbolEqualityComparer.Default); public Dictionary<IFieldSymbol, string> Writes = new(SymbolEqualityComparer.Default); public HashSet<IFieldSymbol> Reads = new(SymbolEqualityComparer.Default); public bool Locks; }
    static readonly HashSet<string> Mut = new() { "Add","Clear","Remove","RemoveAt","RemoveAll","RemoveRange","AddRange","Insert","InsertRange","Enqueue","Dequeue","Push","Pop","TryAdd","Sort","Reverse","Append","UnionWith","ExceptWith","IntersectWith","CopyTo","SetValue","Resize","Fill","Shuffle","TrimExcess","Set" };
    static CSharpCompilation comp; static readonly Dictionary<IMethodSymbol, Info> infos = new(SymbolEqualityComparer.Default);
    static readonly Dictionary<IMethodSymbol, List<IMethodSymbol>> over = new(SymbolEqualityComparer.Default);
    static void Main(string[] a)
    {
        var refs = new List<MetadataReference>(); var src = new List<string>(); string def = "", lang = "9.0";
        foreach (string l in File.ReadLines(a[0]))
            if (l.StartsWith("-r:")) refs.Add(MetadataReference.CreateFromFile(l[3..].Trim('"'))); else if (l.StartsWith("-define:")) def = l[8..]; else if (l.StartsWith("-langversion:")) lang = l[13..]; else if (l.StartsWith("\"")) src.Add(l.Trim('"'));
        LanguageVersionFacts.TryParse(lang, out var lv);
        var po = new CSharpParseOptions(lv, preprocessorSymbols: def.Split(';'));
        comp = CSharpCompilation.Create("x", src.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), po, f)), refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        Console.WriteLine($"files {src.Count}, errors {comp.GetDiagnostics().Count(d => d.Severity == DiagnosticSeverity.Error)}");
        var types = new List<INamedTypeSymbol>(); Collect(comp.Assembly.GlobalNamespace, types);
        foreach (var t in types)
        {
            foreach (var m in t.GetMembers().OfType<IMethodSymbol>()) for (var o = m.OverriddenMethod; o != null; o = o.OverriddenMethod) Over(o, m);
            foreach (var i in t.AllInterfaces) foreach (var im in i.GetMembers().OfType<IMethodSymbol>()) if (t.FindImplementationForInterfaceMember(im) is IMethodSymbol impl) Over(im, impl);
        }
        foreach (var tree in comp.SyntaxTrees) Read(tree);
        Aliases(types);
        var baseT = types.First(t => t.Name == "GraphLayer");
        var layers = types.Where(t => !t.IsAbstract && Bases(t).Contains(baseT, SymbolEqualityComparer.Default)).ToList();
        var L = layers.Select(t => { int o = Order(t); return (t, order: o, tier: o < 30 ? 0 : o / 10, up: Close(Find(t, "Upload")), pr: Close(Find(t, "Prepare"))); }).OrderBy(x => x.order).ToList();
        Console.WriteLine($"layers {L.Count}, tiers {string.Join(" ", L.GroupBy(x => x.tier).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"))}, unreadable orders {L.Count(x => x.order == int.MinValue)}");
        // the context's keys: who shares one while preparing or uploading, who reads it while uploading
        var give = new Dictionary<string, List<(string t, int tier, bool up)>>(); var take = new Dictionary<string, List<(string t, int tier)>>();
        // a layer that says what it needs starts as soon as that stands: whatever else it reads while preparing may not be there yet
        var asks = new Dictionary<string, List<(string t, int tier)>>(); var needs = L.Select(x => (x.t.Name, keys: Needs(x.t))).Where(x => x.keys != null).ToDictionary(x => x.Name, x => x.keys);
        foreach (var tree in comp.SyntaxTrees)
        {
            var sm = comp.GetSemanticModel(tree);
            foreach (var inv in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (sm.GetSymbolInfo(inv).Symbol is not IMethodSymbol m || m.ContainingType?.Name != "GraphContext" || m.Name is not ("Share" or "Shared")) continue;
                var k = inv.ArgumentList.Arguments[0].Expression; var cv = sm.GetConstantValue(k); string key = cv.HasValue ? cv.Value.ToString() : k.ToString(); var own = Owner(sm, inv)?.OriginalDefinition; if (own == null) continue;
                foreach (var x in L)
                {
                    if (m.Name == "Share") { if (x.pr.from.ContainsKey(own)) Put(give, key, (x.t.Name, x.tier, false)); else if (x.up.from.ContainsKey(own)) Put(give, key, (x.t.Name, x.tier, true)); }
                    else { if (x.up.from.ContainsKey(own)) Put(take, key, (x.t.Name, x.tier)); if (needs.ContainsKey(x.t.Name) && x.pr.from.ContainsKey(own)) Put(asks, key, (x.t.Name, x.tier)); }
                }
            }
        }
        static void Put<V>(Dictionary<string, List<V>> d, string k, V v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new(); if (!l.Contains(v)) l.Add(v); }
        int bad = 0; foreach (var (k, readers) in take) if (give.TryGetValue(k, out var gs)) foreach (var r in readers) foreach (var g in gs.Where(g => !g.up && g.tier > r.tier)) { bad++; Console.WriteLine($"KEY {k}: {r.t} (tier {r.tier}) reads it while uploading, {g.t} (tier {g.tier}) shares it while preparing"); }
        foreach (var (k, readers) in asks) foreach (var r in readers) if (!needs[r.t].Contains(k) && give.TryGetValue(k, out var gs) && !gs.Any(g => g.t == r.t) && gs.Any(g => !g.up)) Console.WriteLine($"KEY {k}: {r.t} (tier {r.tier}) reads it while preparing, and does not name it in Needs");
        Console.WriteLine($"layers that say what they need: {needs.Count}");
        Console.WriteLine($"keys shared {give.Count}, read in an upload {take.Count}, read below the tier that shares them {bad}, read but never shared: {string.Join(" ", take.Keys.Where(k => !give.ContainsKey(k)))}");
        var found = new SortedDictionary<string, (int pairs, string ex)>();
        foreach (var A in L) foreach (var B in L.Where(b => b.tier > A.tier))
        {
            foreach (var f in A.up.w.Keys) if (B.pr.w.ContainsKey(f) || B.pr.r.ContainsKey(f)) Note(f, A, B, true, B.pr.w.ContainsKey(f));
            foreach (var f in B.pr.w.Keys) if (!A.up.w.ContainsKey(f) && A.up.r.ContainsKey(f)) Note(f, A, B, false, true);
        }
        void Note(IFieldSymbol f, (INamedTypeSymbol t, int order, int tier, Closure up, Closure pr) A, (INamedTypeSymbol t, int order, int tier, Closure up, Closure pr) B, bool uw, bool pw)
        {
            if (!f.IsStatic && Bases(f.ContainingType).Contains(baseT, SymbolEqualityComparer.Default)) { if (!SymbolEqualityComparer.Default.Equals(A.t, B.t)) { /* a layer's own field: shared only through its instance */ } }
            string k = $"{(f.IsStatic ? "STATIC " : "field  ")}{f.ContainingType.ToDisplayString()}.{f.Name}";
            string ex = $"upload {(uw ? "WRITES" : "reads")} [{Path(A.up, f, uw)}]  prepare {(pw ? "WRITES" : "reads")} [{Path(B.pr, f, pw)}]";
            found[k] = found.TryGetValue(k, out var o) ? (o.pairs + 1, o.ex) : (1, ex);
        }
        foreach (var s in shared.Distinct()) { var by = L.Where(x => x.pr.from.ContainsKey(s.own)).Select(x => x.t.Name).Take(4).ToList(); var up = L.Where(x => x.up.from.ContainsKey(s.own)).Select(x => x.t.Name).Take(4).ToList(); Console.WriteLine($"SHARED changed through a local: {s.what} | in Prepare of {string.Join(",", by)} | in Upload of {string.Join(",", up)}"); }
        foreach (var kv in found.OrderBy(k => k.Key.StartsWith("STATIC") ? 0 : 1).ThenBy(k => k.Key)) Console.WriteLine($"{kv.Key} | {kv.Value.pairs} pairs | {kv.Value.ex}");
    }
    sealed class Closure { public Dictionary<IFieldSymbol, IMethodSymbol> w = new(SymbolEqualityComparer.Default), r = new(SymbolEqualityComparer.Default); public Dictionary<IMethodSymbol, IMethodSymbol> from = new(SymbolEqualityComparer.Default); }
    static string Path(Closure c, IFieldSymbol f, bool w)
    {
        var m = w && c.w.ContainsKey(f) ? c.w[f] : c.r.TryGetValue(f, out var rr) ? rr : c.w[f]; var p = new List<string>();
        while (m != null && p.Count < 12) { p.Add($"{m.ContainingType?.Name}.{m.Name}{(infos.TryGetValue(m, out var i) && i.Locks ? "(lock)" : "")}"); m = c.from[m]; } p.Reverse(); return string.Join(" > ", p);
    }
    static Closure Close(IMethodSymbol root)
    {
        var c = new Closure(); if (root == null) return c; var q = new Queue<IMethodSymbol>(); q.Enqueue(root); c.from[root] = null;
        while (q.Count > 0)
        {
            var m = q.Dequeue(); if (!infos.TryGetValue(m, out var i)) continue;
            foreach (var f in i.Writes.Keys) { if (!f.IsStatic && m.MethodKind == MethodKind.Constructor && SymbolEqualityComparer.Default.Equals(f.ContainingType, m.ContainingType)) continue; if (!c.w.ContainsKey(f)) c.w[f] = m; }
            foreach (var f in i.Reads) if (!c.r.ContainsKey(f)) c.r[f] = m;
            foreach (var n in i.Calls.SelectMany(n => over.TryGetValue(n, out var os) ? os.Prepend(n) : new[] { n }.AsEnumerable())) if (!c.from.ContainsKey(n)) { c.from[n] = m; q.Enqueue(n); }
        }
        return c;
    }
    static void Over(IMethodSymbol o, IMethodSymbol m) { o = o.OriginalDefinition; if (!over.TryGetValue(o, out var l)) over[o] = l = new(); l.Add(m.OriginalDefinition); }
    static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol t) { for (; t != null; t = t.BaseType) yield return t; }
    static IMethodSymbol Find(INamedTypeSymbol t, string n) => Bases(t).SelectMany(b => b.GetMembers(n).OfType<IMethodSymbol>()).FirstOrDefault(m => !m.IsAbstract)?.OriginalDefinition;
    static int Order(INamedTypeSymbol t)
    {
        foreach (var b in Bases(t)) foreach (var p in b.GetMembers("Order").OfType<IPropertySymbol>())
        {
            if (p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax s) continue;
            var e = s.ExpressionBody?.Expression ?? s.DescendantNodes().OfType<ReturnStatementSyntax>().FirstOrDefault()?.Expression ?? s.Initializer?.Value; if (e == null) continue;
            var v = comp.GetSemanticModel(e.SyntaxTree).GetConstantValue(e); if (v.HasValue && v.Value is int i) return i; return int.MinValue;
        }
        return int.MinValue;
    }
    /// <summary>The keys a layer names in Needs, read from the code: a list written there, or in a static field; null when it names none.</summary>
    static HashSet<string> Needs(INamedTypeSymbol t)
    {
        foreach (var b in Bases(t)) foreach (var p in b.GetMembers("Needs").OfType<IPropertySymbol>())
        {
            if (p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax s || s.ExpressionBody?.Expression is not { } e || e.ToString() == "null") return null;
            if (comp.GetSemanticModel(e.SyntaxTree).GetSymbolInfo(e).Symbol is IFieldSymbol f && f.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: { } v }) e = v;
            var sm = comp.GetSemanticModel(e.SyntaxTree); var list = (e as InitializerExpressionSyntax) ?? e.DescendantNodes().OfType<InitializerExpressionSyntax>().FirstOrDefault();
            return new HashSet<string>(list == null ? Enumerable.Empty<string>() : list.Expressions.Select(x => sm.GetConstantValue(x) is { HasValue: true } c ? c.Value.ToString() : x.ToString()));
        }
        return null;
    }
    static void Collect(INamespaceOrTypeSymbol n, List<INamedTypeSymbol> to) { foreach (var m in n.GetMembers()) { if (m is INamespaceSymbol ns) Collect(ns, to); else if (m is INamedTypeSymbol t) { to.Add(t); Collect(t, to); } } }
    static void Read(SyntaxTree tree)
    {
        var sm = comp.GetSemanticModel(tree);
        foreach (var n in tree.GetRoot().DescendantNodes())
        {
            if (n is LockStatementSyntax && Owner(sm, n) is { } lo) Get(lo).Locks = true;
            if (n is not (IdentifierNameSyntax or GenericNameSyntax or ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax or ElementAccessExpressionSyntax or ConstructorInitializerSyntax)) continue;
            var s = sm.GetSymbolInfo(n).Symbol; if (s == null) continue;
            var own = Owner(sm, n); if (own == null) continue; var i = Get(own);
            if (s is IMethodSymbol m) i.Calls.Add((m.ReducedFrom ?? m).OriginalDefinition);
            else if (s is IPropertySymbol p) { bool w = Written((ExpressionSyntax)n, out bool rd); p = p.OriginalDefinition;
                var auto = p.ContainingType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, p));
                if (auto != null) { if (w || Mutated(sm, (ExpressionSyntax)n)) i.Writes[auto] = ""; else i.Reads.Add(auto); }
                if (w && p.SetMethod != null) i.Calls.Add(p.SetMethod.OriginalDefinition); if ((!w || rd) && p.GetMethod != null) i.Calls.Add(p.GetMethod.OriginalDefinition); }
            else if (s is IFieldSymbol f && !f.IsConst && f.ContainingType?.TypeKind != TypeKind.Enum && n is IdentifierNameSyntax) { f = f.OriginalDefinition; if (Written((ExpressionSyntax)n, out _) || Mutated(sm, (ExpressionSyntax)n)) i.Writes[f] = ""; else i.Reads.Add(f); }
            else if (s is IEventSymbol) { }
        }
    }
    static readonly Dictionary<IMethodSymbol, HashSet<int>> mutPar = new(SymbolEqualityComparer.Default);
    static readonly List<(IMethodSymbol own, string what)> shared = new();
    static void Aliases(List<INamedTypeSymbol> types)
    {
        var calls = new List<(IMethodSymbol own, IMethodSymbol to, int at, ISymbol what, ExpressionSyntax e, SemanticModel sm)>();
        foreach (var tree in comp.SyntaxTrees)
        {
            var sm = comp.GetSemanticModel(tree);
            foreach (var id in tree.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                var s = sm.GetSymbolInfo(id).Symbol; if (s is not (IParameterSymbol or ILocalSymbol)) continue; if (s.Name == "this") continue;
                var ty = (s as IParameterSymbol)?.Type ?? ((ILocalSymbol)s).Type; if (ty.IsValueType || ty.SpecialType == SpecialType.System_String) continue;
                if (!Mutated(sm, id)) continue; var own = Owner(sm, id); if (own == null) continue;
                if (s is IParameterSymbol p) { if (SymbolEqualityComparer.Default.Equals((p.ContainingSymbol as IMethodSymbol)?.OriginalDefinition, own.OriginalDefinition)) Par(own).Add(p.Ordinal); }
                else Local(sm, (ILocalSymbol)s, own, 0);
            }
            foreach (var arg in tree.GetRoot().DescendantNodes().OfType<ArgumentSyntax>())
            {
                if (arg.Parent?.Parent is not (InvocationExpressionSyntax or ObjectCreationExpressionSyntax)) continue;
                if (sm.GetSymbolInfo(arg.Parent.Parent).Symbol is not IMethodSymbol m) continue; var own = Owner(sm, arg); if (own == null) continue;
                int at = arg.NameColon != null ? m.Parameters.FirstOrDefault(q => q.Name == arg.NameColon.Name.Identifier.Text)?.Ordinal ?? -1 : ((ArgumentListSyntax)arg.Parent).Arguments.IndexOf(arg); if (at < 0) continue;
                if (m.ReducedFrom != null) { m = m.ReducedFrom; at++; }
                calls.Add((own, m.OriginalDefinition, at, sm.GetSymbolInfo(arg.Expression).Symbol, arg.Expression, sm));
            }
        }
        for (bool more = true; more;)
        {
            more = false;
            foreach (var c in calls) if (c.what is IParameterSymbol p && Hits(c.to, c.at) && SymbolEqualityComparer.Default.Equals((p.ContainingSymbol as IMethodSymbol)?.OriginalDefinition, c.own.OriginalDefinition)) more |= Par(c.own).Add(p.Ordinal);
        }
        foreach (var c in calls.Where(c => Hits(c.to, c.at))) if (c.what is ILocalSymbol l) Local(c.sm, l, c.own, 0); else Field(c.what, c.own);
    }
    static bool Hits(IMethodSymbol m, int at) => mutPar.TryGetValue(m, out var s) && s.Contains(at) || over.TryGetValue(m, out var os) && os.Any(o => mutPar.TryGetValue(o, out var t) && t.Contains(at));
    static HashSet<int> Par(IMethodSymbol m) { m = m.OriginalDefinition; if (!mutPar.TryGetValue(m, out var s)) mutPar[m] = s = new(); return s; }
    static void Field(ISymbol s, IMethodSymbol own)
    {
        if (s is IFieldSymbol f && !f.IsConst) Get(own).Writes[f.OriginalDefinition] = "";
        else if (s is IPropertySymbol p && p.OriginalDefinition.ContainingType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, p.OriginalDefinition)) is { } a) Get(own).Writes[a] = "";
    }
    static void Local(SemanticModel sm, ILocalSymbol l, IMethodSymbol own, int deep)
    {
        if (deep > 4) return; var d = l.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(); ExpressionSyntax e = (d as VariableDeclaratorSyntax)?.Initializer?.Value ?? (d as ForEachStatementSyntax)?.Expression; if (e == null) return;
        while (true) { if (e is ParenthesizedExpressionSyntax pe) e = pe.Expression; else if (e is ElementAccessExpressionSyntax ea) e = ea.Expression; else if (e is CastExpressionSyntax ce) e = ce.Expression; else if (e is BinaryExpressionSyntax be && be.IsKind(SyntaxKind.CoalesceExpression)) e = be.Left; else break; }
        var s = sm.GetSymbolInfo(e).Symbol;
        if (s is ILocalSymbol o) Local(sm, o, own, deep + 1);
        else if (s is IMethodSymbol m && m.Name == "Shared") shared.Add((own.OriginalDefinition, $"{e} as {l.Name} in {own.ContainingType.Name}.{own.Name}"));
        else Field(s, own);
    }
    static ExpressionSyntax Whole(ExpressionSyntax e) { while (e.Parent is MemberAccessExpressionSyntax ma && ma.Name == e) e = ma; return e; }
    static bool Written(ExpressionSyntax e, out bool also)
    {
        also = false; e = Whole(e); while (e.Parent is ParenthesizedExpressionSyntax pp) e = pp;
        if (e.Parent is AssignmentExpressionSyntax a && a.Left == e) { also = !a.IsKind(SyntaxKind.SimpleAssignmentExpression); return true; }
        if (e.Parent is PrefixUnaryExpressionSyntax pu && (pu.IsKind(SyntaxKind.PreIncrementExpression) || pu.IsKind(SyntaxKind.PreDecrementExpression))) return also = true;
        if (e.Parent is PostfixUnaryExpressionSyntax po && (po.IsKind(SyntaxKind.PostIncrementExpression) || po.IsKind(SyntaxKind.PostDecrementExpression))) return also = true;
        if (e.Parent is ArgumentSyntax ar && (ar.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || ar.RefKindKeyword.IsKind(SyntaxKind.OutKeyword))) return also = true;
        return false;
    }
    static bool Mutated(SemanticModel sm, ExpressionSyntax e)
    {
        e = Whole(e);
        for (var x = e; ; )
        {
            if (x.Parent is ElementAccessExpressionSyntax ea && ea.Expression == x) { if (Written(ea, out _)) return true; x = ea; continue; }                   // f[i] = , f[i].x =
            if (x.Parent is MemberAccessExpressionSyntax ma && ma.Expression == x)
            {
                var s = sm.GetSymbolInfo(ma).Symbol; if (s is IMethodSymbol m) return Mut.Contains(m.Name) && !m.IsStatic;
                if (s is IFieldSymbol mf && mf.ContainingType.IsValueType) { if (Written(ma, out _)) return true; x = ma; continue; }
                return false;
            }
            if (x.Parent is ArgumentSyntax arg && arg.Parent?.Parent is InvocationExpressionSyntax inv && sm.GetSymbolInfo(inv).Symbol is IMethodSymbol am && am.ContainingType.Name == "Array" && Mut.Contains(am.Name)) return true;
            return false;
        }
    }
    /// a lambda that is put into a field, a property, an event or a delegate parameter of a method of our own that only stores it
    static bool Deferred(SemanticModel sm, AnonymousFunctionExpressionSyntax l)
    {
        SyntaxNode x = l; while (x.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax or ConditionalExpressionSyntax) x = x.Parent;
        if (x.Parent is AssignmentExpressionSyntax a && a.Right == x) return sm.GetSymbolInfo(a.Left).Symbol is not ILocalSymbol;
        return false;
    }
    static Info Get(IMethodSymbol m) { m = m.OriginalDefinition; if (!infos.TryGetValue(m, out var i)) infos[m] = i = new Info(); return i; }
    static IMethodSymbol Owner(SemanticModel sm, SyntaxNode n)
    {
        for (var p = n.Parent; p != null; p = p.Parent)
        {
            if (p is AnonymousFunctionExpressionSyntax lam && Deferred(sm, lam)) return null;                                                                 // a handler kept for later
            if (p is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax) continue;                                                              // belongs to the method around it
            if (p is AccessorDeclarationSyntax or BaseMethodDeclarationSyntax) return sm.GetDeclaredSymbol(p) as IMethodSymbol;
            if (p is PropertyDeclarationSyntax pd) return pd.ExpressionBody != null && pd.ExpressionBody.Span.Contains(n.Span) ? (sm.GetDeclaredSymbol(pd) as IPropertySymbol)?.GetMethod : null;
            if (p is IndexerDeclarationSyntax id) return id.ExpressionBody != null && id.ExpressionBody.Span.Contains(n.Span) ? (sm.GetDeclaredSymbol(id) as IPropertySymbol)?.GetMethod : null;
            if (p is TypeDeclarationSyntax) return null;
        }
        return null;
    }
}
