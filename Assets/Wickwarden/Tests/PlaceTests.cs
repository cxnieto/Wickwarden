using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Wick.Core;

/// Opens each scene as it is saved and checks that a night can be played in it.
public class PlaceTests
{
    static readonly int[] places = { 0, 1, 2, 3, 4 };
    static readonly string[] doors = { "candle", "gate", "w_arch", "m_gate", "g_gate", "c_gate" };

    static void In(int place, Action<Land, Town, List<Piece>> check)
    {
        Sample.Use();
        var land = Land.All[place];
        var scene = EditorSceneManager.OpenScene($"Assets/Wickwarden/Scenes/{land.Scene}.unity", OpenSceneMode.Additive);
        try
        {
            var town = scene.GetRootGameObjects().Select(g => g.GetComponent<Town>()).First(t => t);
            check(land, town, town.GetComponentsInChildren<Piece>().ToList());
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    static float Far(Prop p, float x, float z) => Mathf.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z));

    [TestCaseSource(nameof(places))]
    public void NothingIsLeftUnwired(int place) => In(place, (land, town, pieces) =>
    {
        Assert.AreSame(Sample.Catalog.places[place], town.Card);
        var p = new SerializedObject(town).GetIterator();
        while (p.NextVisible(true)) if (p.propertyType == SerializedPropertyType.ObjectReference) Assert.IsTrue(p.objectReferenceValue, land.Name + ": " + p.name);
        Assert.AreEqual(1, pieces.Count(q => q.name == "candle"));
        Assert.IsTrue(town.transform.Find("Ground").GetComponent<MeshCollider>().sharedMesh);
        Assert.AreEqual(land.Roof, (bool)town.transform.Find("Roof"));
        Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == town.gameObject.scene.path));
    });

    [TestCaseSource(nameof(places))]
    public void TheRoadsAreOpen(int place) => In(place, (land, town, pieces) =>
    {
        var solid = pieces.Select(q => q.Prop).Where(q => q.Solid && !doors.Contains(q.Model)).ToList();
        foreach (var g in Room.Gates)
            for (float t = 0.12f; t <= 1f; t += 0.02f)
                foreach (var q in solid) Assert.Greater(Far(q, g.x * t, g.z * t), q.Radius * 0.7f, $"{land.Name}: {q.Model} blocks the way at {g.x * t:0},{g.z * t:0}");
    });

    [TestCaseSource(nameof(places))]
    public void EverythingStandsOnTheGround(int place) => In(place, (land, town, pieces) =>
    {
        foreach (var q in pieces) Assert.AreEqual(land.Ground(q.transform.position.x, q.transform.position.z), q.transform.position.y, 0.3f, land.Name + ": " + q.name);
    });

    [TestCaseSource(nameof(places))]
    public void ThereIsRoomForTraps(int place) => In(place, (land, town, pieces) =>
    {
        var p = pieces.Select(q => q.Prop).ToList();
        Assert.IsFalse(Room.CanBuild(p, new List<Placed>(), 0.5f, 0.5f));
        foreach (var g in Room.Gates) Assert.IsTrue(Room.CanBuild(p, new List<Placed>(), g.x * 0.42f, g.z * 0.42f), land.Name);
        Assert.IsFalse(Room.CanBuild(p, new List<Placed> { new Placed { x = 0f, z = 16.4f } }, 1f, 16.4f));
    });

    [Test]
    public void EveryCardHasItsPrefab()
    {
        var c = Sample.Catalog;
        foreach (var w in c.weapons) Assert.IsTrue(w.prefab, w.name);
        foreach (var t in c.traps) Assert.IsTrue(t.prefab, t.name);
        foreach (var f in c.foes)
        {
            var s = f.prefab.GetComponent<Shape>();
            Assert.IsTrue(s.body && s.head && s.skin && s.fire, f.name);
            Assert.Greater(s.head.transform.position.y, f.stats.Height * 0.45f, f.name + "'s head");
        }
    }
}
