namespace ASD
{
    using ASD.Graphs;
    using System.Collections.Generic;

    public class Lab03 : System.MarshalByRefObject
    {
        // Część I
        // Funkcja zwracajaca kwadrat danego grafu.
        // Kwadratem grafu nazywamy graf o takim samym zbiorze wierzchołków jak graf pierwotny, w którym wierzchołki
        // połączone sa krawędzią jeśli w grafie pierwotnym były polączone krawędzia bądź ścieżką złożoną z 2 krawędzi
        // (ale pętli, czyli krawędzi o początku i końcu w tym samym wierzchołku, nie dodajemy!).
        public Graph Square(Graph graph)
        {
            var g = (Graph)graph.Clone();
            for (var v = 0; v < g.VertexCount; v++)
            {
                foreach (var u in graph.OutNeighbors(v))
                {
                    foreach (var w in graph.OutNeighbors(u))
                    {
                        if (w != v) g.AddEdge(v, w);
                    }
                }
            }

            return g;
        }

        // Część II
        // Funkcja zwracająca Graf krawędziowy danego grafu.
        // Wierzchołki grafu krawędziwego odpowiadają krawędziom grafu pierwotnego, wierzcholki grafu krawędziwego
        // połączone sa krawędzią jeśli w grafie pierwotnym z krawędzi odpowiadającej pierwszemu z nich można przejść
        // na krawędź odpowiadającą drugiemu z nich przez wspólny wierzchołek.

        // Tablicę names tworzymy i wypełniamy według następującej zasady.
        // Każdemu wierzchołkowi grafu krawędziowego odpowiada element tablicy names (o indeksie równym numerowi wierzchołka)
        // zawierający informację z jakiej krawędzi grafu pierwotnego wierzchołek ten powstał.
        // Np.dla wierzchołka powstałego z krawedzi <0,1> do tablicy zapisujemy krotke (0, 1) - przyda się w dalszych etapach
        public Graph LineGraph(Graph graph, out (int x, int y)[] names)
        {
            var g = new Graph(graph.EdgeCount, graph.Representation);
            var i = 0;
            names = new (int x, int y)[graph.EdgeCount];

            foreach (var e in graph.DFS().SearchAll())
            {
                if (e.From > e.To) continue;
                names[i] = (e.From, e.To);
                for (var j = 0; j < i; j++)
                {
                    if (names[j].x == e.From || names[j].x == e.To || names[j].y == e.From || names[j].y == e.To)
                        g.AddEdge(i, j);
                }

                i++;
            }

            return g;
        }

        // Część III
        // Funkcja znajdujaca poprawne kolorowanie wierzchołków danego grafu nieskierowanego.
        // Kolorowanie wierzchołków jest poprawne, gdy każde dwa sąsiadujące wierzchołki mają różne kolory
        // Funkcja ma szukać kolorowania według następujacego algorytmu zachłannego:

        // Dla wszystkich wierzchołków v (od 0 do n-1)
        // pokoloruj wierzcholek v kolorem o najmniejszym możliwym numerze(czyli takim, na który nie są pomalowani jego sąsiedzi)
        // Kolory numerujemy począwszy od 0.

        // UWAGA: Podany opis wyznacza kolorowanie jednoznacznie, jakiekolwiek inne kolorowanie, nawet jeśli spełnia formalnie
        // definicję kolorowania poprawnego, na potrzeby tego zadania będzie uznane za błędne.

        // Funkcja zwraca liczbę użytych kolorów (czyli najwyższy numer użytego koloru + 1),
        // a w tablicy colors zapamiętuje kolory poszczególnych wierzchołkow.
        public int VertexColoring(Graph graph, out int[] colors)
        {
            var cs = new int[graph.VertexCount];
            for (var i = 0; i < graph.VertexCount; i++) cs[i] = -1;
            cs[0] = 0;
            var maxColor = 0;

            for (var v = 1; v < graph.VertexCount; v++)
            {
                var color = 0;
                var cols = graph.OutNeighbors(v).Select(u => cs[u]).ToHashSet();
                while (cols.Contains(color)) color++;
                if (color > maxColor) maxColor = color;
                cs[v] = color;
            }

            colors = cs;
            return maxColor + 1;
        }

        // Funkcja znajduje silne kolorowanie krawędzi danego grafu.
        // Silne kolorowanie krawędzi grafu jest poprawne gdy każde dwie krawędzie, które są ze sobą sąsiednie
        // (czyli można przejść z jednej na drugą przez wspólny wierzchołek)
        // albo są połączone inną krawędzią(czyli można przejść z jednej na drugą przez ową inną krawędź), mają różne kolory.

        // Należy zwrocić nowy graf, który będzie miał strukturę identyczną jak zadany graf,
        // ale w wagach krawędzi zostaną zapisane przydzielone kolory.

        // Wskazówka - to bardzo proste.Należy wykorzystać wszystkie poprzednie funkcje.
        // Zastanowić się co możemy powiedzieć o kolorowaniu wierzchołków kwadratu grafu krawędziowego?
        // Jak się to ma do silnego kolorowania krawędzi grafu pierwotnego?
        public int StrongEdgeColoring(Graph graph, out Graph<int> coloredGraph)
        {
            var lg = LineGraph(graph, out (int, int)[] names);
            var sq = Square(lg);
            
            var colorsUsed = VertexColoring(sq, out int[] colors);
            
            coloredGraph = new Graph<int>(graph.VertexCount, graph.Representation);

            var i = 0;
            foreach (var e in names)
            {
                coloredGraph.AddEdge(e.Item1, e.Item2);
                coloredGraph.SetEdgeWeight(e.Item1, e.Item2, colors[i++]);
            }
            
            return colorsUsed;
        }
    }
}