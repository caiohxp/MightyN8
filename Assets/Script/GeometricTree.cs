using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class FruitSpawnPoint
{
    [Tooltip("Empty filho posicionado no galho onde o fruto vai nascer")]
    public Transform spawnPoint;
    [Tooltip("Opcional: se vazio, usa o Default Fruit Prefab da árvore")]
    public GameObject customPrefab;
    [Tooltip("Valor que este fruto vai dar ao Otto (ex: 2, 3, -1)")]
    public int fruitValue = 2;
}

public class GeometricTree : MonoBehaviour
{
    [Header("Fruit Configuration")]
    public GameObject defaultFruitPrefab;
    public List<FruitSpawnPoint> fruitSpawnPoints = new List<FruitSpawnPoint>();

    [Header("Respawn")]
    [Tooltip("Se marcado, a árvore gera outro fruto no mesmo galho após ser coletado")]
    public bool respawnFruits = true;
    public float respawnTime = 8f;

    void Start()
    {
        for (int i = 0; i < fruitSpawnPoints.Count; i++)
        {
            SpawnFruitAt(i);
        }
    }

    void SpawnFruitAt(int index)
    {
        FruitSpawnPoint slot = fruitSpawnPoints[index];
        if (slot.spawnPoint == null) return;

        GameObject prefab = slot.customPrefab != null ? slot.customPrefab : defaultFruitPrefab;
        if (prefab == null) return;

        GameObject newFruit = Instantiate(prefab, slot.spawnPoint.position, Quaternion.identity, slot.spawnPoint);

        GeometricFruit fruitScript = newFruit.GetComponent<GeometricFruit>();
        if (fruitScript != null)
        {
            fruitScript.SetValue(slot.fruitValue);

            if (respawnFruits)
            {
                int capturedIndex = index;
                fruitScript.OnCollected += () => StartCoroutine(RespawnRoutine(capturedIndex));
            }
        }
    }

    IEnumerator RespawnRoutine(int index)
    {
        yield return new WaitForSeconds(respawnTime);
        SpawnFruitAt(index);
    }
}