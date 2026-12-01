using System;
using System.Collections.Generic;
using UnityEngine;

namespace KubGU {
// Perfect maze: randomized depth-first search creates a spanning tree.
public sealed class CampusMap {
    public int Size { get; }
    public bool[,] Open { get; }
    public readonly List<Vector2Int> Cells = new List<Vector2Int>();
    public static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    // An authored campus uses the same A* implementation as the procedural challenge.
    public CampusMap(bool[,] open) {
        if(open==null||open.GetLength(0)!=open.GetLength(1)) throw new ArgumentException("Square grid required");
        Size=open.GetLength(0);Open=(bool[,])open.Clone();
        for(int x=0;x<Size;x++)for(int y=0;y<Size;y++)if(Open[x,y])Cells.Add(new Vector2Int(x,y));
    }
    public CampusMap(int size, int seed) {
        if (size < 7 || size % 2 == 0) throw new ArgumentException("Size must be odd and >= 7");
        Size = size; Open = new bool[size,size]; var random = new System.Random(seed);
        var stack = new Stack<Vector2Int>(); var start = new Vector2Int(1,1);
        Open[1,1] = true; stack.Push(start);
        while(stack.Count > 0) {
            var c = stack.Peek(); var choices = new List<Vector2Int>();
            foreach(var d in Directions) { var n = c + d*2; if(n.x>0 && n.y>0 && n.x<size-1 && n.y<size-1 && !Open[n.x,n.y]) choices.Add(n); }
            if(choices.Count==0) { stack.Pop(); continue; }
            var next = choices[random.Next(choices.Count)]; var mid=(c+next)/2;
            Open[mid.x,mid.y]=true; Open[next.x,next.y]=true; stack.Push(next);
        }
        for(int x=0;x<size;x++) for(int y=0;y<size;y++) if(Open[x,y]) Cells.Add(new Vector2Int(x,y));
    }
    public bool Walkable(Vector2Int c) => c.x>=0 && c.y>=0 && c.x<Size && c.y<Size && Open[c.x,c.y];
    public Dictionary<Vector2Int,int> Distances(Vector2Int start) {
        if(!Walkable(start)) throw new ArgumentException("BFS start must be walkable", nameof(start));
        var result=new Dictionary<Vector2Int,int>(); var queue=new Queue<Vector2Int>();
        result[start]=0; queue.Enqueue(start);
        while(queue.Count>0) { var c=queue.Dequeue(); foreach(var d in Directions) { var n=c+d; if(Walkable(n)&&!result.ContainsKey(n)) { result[n]=result[c]+1; queue.Enqueue(n); } } }
        return result;
    }
    // Manhattan heuristic is admissible and consistent for four-neighbour unit edges.
    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int target) {
        var empty=new List<Vector2Int>(); if(!Walkable(start)||!Walkable(target)) return empty;
        var frontier=new List<Vector2Int>{start}; var parent=new Dictionary<Vector2Int,Vector2Int>();
        var cost=new Dictionary<Vector2Int,int>{{start,0}}; var closed=new HashSet<Vector2Int>();
        while(frontier.Count>0) {
            int best=0; for(int i=1;i<frontier.Count;i++) if(cost[frontier[i]]+H(frontier[i],target)<cost[frontier[best]]+H(frontier[best],target)) best=i;
            var current=frontier[best]; frontier.RemoveAt(best);
            if(current==target) { var path=new List<Vector2Int>{current}; while(parent.ContainsKey(current)) {current=parent[current];path.Add(current);} path.Reverse(); return path; }
            closed.Add(current);
            foreach(var d in Directions) { var n=current+d; if(!Walkable(n)||closed.Contains(n)) continue;
                int g=cost[current]+1; if(!cost.ContainsKey(n)||g<cost[n]) {cost[n]=g;parent[n]=current;if(!frontier.Contains(n))frontier.Add(n);}
            }
        }
        return empty;
    }
    static int H(Vector2Int a,Vector2Int b)=>Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y);
}
}
