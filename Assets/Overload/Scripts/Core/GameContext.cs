using UnityEngine;

namespace Overload
{
    public class GameContext
    {
        public MaterialLibrary Materials;
        public FxManager Fx;
        public AudioManager Audio;
        public Arena Arena;
        public PlayerController Player;
        public ArenaCamera CameraRig;
        public GameUI UI;
        public WorldHealthBars Bars;
        public PoolManager Pool;
        public WaveSpawner Spawner;
        public PickupSpawner Pickups;
        public GameFeel Feel;
        public GameManager Game;
        public Camera MainCamera;
    }
}
