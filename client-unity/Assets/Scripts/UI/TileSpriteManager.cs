using UnityEngine;

[CreateAssetMenu(fileName = "TileSpriteManager", menuName = "Match3/Tile Sprite Manager")]
public class TileSpriteManager : ScriptableObject
{
    [Header("Base Tile Sprites")]
    [Tooltip("Red gemstone tile sprite")]
    public Sprite redTileSprite;
    [Tooltip("Blue gemstone tile sprite")]
    public Sprite blueTileSprite;
    [Tooltip("Green gemstone tile sprite")]
    public Sprite greenTileSprite;
    [Tooltip("Yellow gemstone tile sprite")]
    public Sprite yellowTileSprite;
    [Tooltip("Purple gemstone tile sprite")]
    public Sprite purpleTileSprite;
    
    [Header("Special Tile Sprites")]
    [Tooltip("Horizontal line blaster sprite")]
    public Sprite rowSpecialSprite;
    [Tooltip("Vertical line blaster sprite")]
    public Sprite colSpecialSprite;
    [Tooltip("Bomb sprite")]
    public Sprite bombSpecialSprite;
    [Tooltip("Rainbow sprite")]
    public Sprite rainbowSpecialSprite;
    
    [Header("Settings")]
    public float effectDuration = 0.5f;
    public float waveDelay = 0.3f;
    public AnimationCurve effectCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
}
