using UnityEngine;
namespace NavalStrike
{
    [CreateAssetMenu(menuName="Naval Strike/Model Override Library")]
    public class NavalAssetLibrary : ScriptableObject
    {
        [Header("Drag imported FBX or Prefab here, then use NAVAL STRIKE > REBUILD")]
        public GameObject playerShipPrefab;
        public GameObject enemyDestroyerPrefab;
        public GameObject enemyFrigatePrefab;
        public GameObject submarinePrefab;
        public GameObject oceanPrefab;
        [Header("Player ship model transform within ship root")]
        public Vector3 playerModelScale=Vector3.one;
        public Vector3 playerModelOffset=Vector3.zero;
        [Header("Enemy ship model transform")]
        public Vector3 enemyModelScale=Vector3.one;
        public Vector3 enemyModelOffset=Vector3.zero;
        [Header("Ocean model transform")]
        public Vector3 oceanModelScale=Vector3.one;
    }
}
