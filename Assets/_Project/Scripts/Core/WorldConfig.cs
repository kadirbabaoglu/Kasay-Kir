using System;
using UnityEngine;

namespace KasayiKir
{
    // Bir dünyanın ayarları ve bölüm listesi. Bölümün kendisi 40x60 PNG'dir.
    [CreateAssetMenu(menuName = "Ball Heist/Dünya", fileName = "World")]
    public class WorldConfig : ScriptableObject
    {
        public int worldNumber = 1;
        public string worldName = "Banka kasası";
        [Range(15f, 40f)] public float paddleWidthPercent = 30f;
        public float defaultBallSpeed = 10f;
        public LevelEntry[] levels = new LevelEntry[0];
    }

    [Serializable]
    public class LevelEntry
    {
        public Texture2D map;
        [Min(1)] public int startBalls = 1;
        [Tooltip("2. yıldız için kasa açılırken ekranda olması gereken en az top")]
        [Min(0)] public int twoStarBalls = 30;
        [Tooltip("0 ise dünyanın varsayılan hızı kullanılır")]
        public float ballSpeed;
        public bool boss;
    }
}
