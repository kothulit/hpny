// unity command script eval --file Tools/CheckQuidditch.cs (Edit Mode)
using System;
using UnityEngine;
using UnityEditor;
using Hpny;

var plan = AssetDatabase.LoadAssetAtPath<TournamentPlan>("Assets/GameData/Tournament.asset");
for (int starter = 0; starter < 2; starter++)
for (int mask = 0; mask < 1024; mask++)
{
    var d = plan.CreateSession("14_Quidditch");
    d.step = 1;
    d.quidditch = new QuidditchProgress();
    var g = d.quidditch;
    int[] expected = new int[2];
    for (int i = 0; i < 10; i++)
    {
        int side = (starter + i) % 2;
        bool hit = (mask & (1 << i)) != 0;
        if (!g.Record(side, hit) || g.Record(side, !hit)) throw new Exception("Turn");
        if (hit) expected[side] += 2;
        if (i == 4)
        {
            d = JsonUtility.FromJson<TournamentState>(JsonUtility.ToJson(d));
            if (!plan.Supports(d)) throw new Exception("Save");
            g = d.quidditch;
        }
        if (g.Result(side,i/2) != hit || g.Score(side) != expected[side]) throw new Exception("Score");
    }
    if (!g.Finished || g.Record(starter,true) || !g.Undo() || g.Finished || g.Turn == starter)
        throw new Exception("Limit or undo");
    g.Record(g.Turn, (mask & 512) != 0);
    d.signer = d.right;
    d.contract = "Dark";
    int bonus = expected[1] >= 8 ? 10 : -5;
    if (!d.Complete(plan,d.scene,g.Score(0),g.Score(1)) || d.quidditch != null ||
        d.leftScore != expected[0] || d.rightScore != expected[1]+bonus ||
        d.Complete(plan,"14_Quidditch",10,10)) throw new Exception("Contract");
}
return "OK: 2048 matches, both starters, save, turn order, undo, scores, contracts.";
