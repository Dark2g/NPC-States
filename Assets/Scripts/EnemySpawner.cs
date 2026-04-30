using Unity.Netcode;
using UnityEngine;


public class EnemySpawner : NetworkBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Vector3 spawnPosition = Vector3.zero;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        enemy.GetComponent<NetworkObject>().Spawn(destroyWithScene: true);
    }
}
