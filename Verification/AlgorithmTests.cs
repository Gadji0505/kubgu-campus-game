using System;
using KubGU;
using UnityEngine;
class Tests {
static void Main(){int checks=0;for(int size=13;size<=17;size+=2)for(int seed=0;seed<40;seed++){
var m=new CampusMap(size,seed);var same=new CampusMap(size,seed);var start=new Vector2Int(1,1);var d=m.Distances(start);
if(d.Count!=m.Cells.Count)throw new Exception("Connectivity");
foreach(var c in m.Cells){if(!same.Walkable(c))throw new Exception("Seed");var p=m.FindPath(start,c);if(p.Count-1!=d[c])throw new Exception("Shortest path");if(p[0]!=start||p[p.Count-1]!=c)throw new Exception("Endpoints");for(int i=1;i<p.Count;i++)if(!m.Walkable(p[i])||(p[i]-p[i-1]).sqrMagnitude!=1)throw new Exception("Step");checks++;}
if(m.FindPath(start,new Vector2Int(-1,-1)).Count!=0)throw new Exception("Invalid target");
}
try{new CampusMap(8,0);throw new Exception("Size validation");}catch(ArgumentException){}
Console.WriteLine("PASS: 120 mazes; "+checks+" paths. Connectivity, seed determinism, A* vs BFS, valid steps and endpoints, invalid targets and sizes.");}
}
