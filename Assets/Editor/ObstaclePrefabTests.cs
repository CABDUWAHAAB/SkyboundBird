using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ObstaclePrefabTests
{
    const string BasePath = "Assets/Prefabs/ObstacleBase.prefab";

    static GameObject[] Variants() => Enumerable.Range(1, 9)
        .Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/ObstacleVariant{i:00}.prefab")).ToArray();

    static Transform[] OpenPillars(GameObject obstacle) => Enumerable.Range(1, 3)
        .Select(i => obstacle.transform.Find($"Pillar {i}")).Where(p => p.Find("Top").gameObject.activeSelf).ToArray();

    [Test]
    public void EveryObstacleHasExactlyOneGapWithTheScoreGateInIt()
    {
        foreach (GameObject variant in Variants())
        {
            Transform open = OpenPillars(variant).Single();
            float bottom = open.Find("Bottom").GetComponent<BoxCollider>().size.y;
            float top = open.Find("Top").localPosition.y;
            BoxCollider gate = variant.GetComponentInChildren<ScoreGate>().GetComponent<BoxCollider>();

            Assert.That(top - bottom, Is.EqualTo(3f).Within(0.01f), variant.name);
            Assert.That(gate.transform.localPosition.x, Is.EqualTo(open.localPosition.x).Within(0.01f), variant.name);
            Assert.That(gate.transform.localPosition.y, Is.EqualTo((top + bottom) / 2f).Within(0.01f), variant.name);
        }
    }

    [Test]
    public void AllNineVariantsHaveADifferentGapAndShareTheBasePrefab()
    {
        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
        GameObject[] variants = Variants();

        Assert.That(variants.Select(v => v.GetComponentInChildren<ScoreGate>().transform.localPosition).Distinct().Count(), Is.EqualTo(9));
        Assert.That(variants.All(v => PrefabUtility.GetCorrespondingObjectFromSource(v) == basePrefab));
    }

    [Test]
    public void AllObstaclesUseOneMaterial()
    {
        var materials = Variants().SelectMany(v => v.GetComponentsInChildren<Renderer>(true)).SelectMany(r => r.sharedMaterials).Distinct();
        Assert.That(materials.Count(), Is.EqualTo(1));
    }
}
