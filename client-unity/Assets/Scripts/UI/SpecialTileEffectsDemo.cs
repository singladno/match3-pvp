using UnityEngine;
using UnityEngine.UI;

public class SpecialTileEffectsDemo : MonoBehaviour {
  [Header("Demo Controls")]
  public BoardView boardView;
  public Button testRowEffectButton;
  public Button testColEffectButton;
  public Button testBombEffectButton;
  public Button testRainbowEffectButton;
  public Button testWaveEffectButton;
  public Button simpleTestButton; // Simple test button

  void Start() {
    if (testRowEffectButton) {
      testRowEffectButton.onClick.AddListener(() => TestRowEffect());
    }
    if (testColEffectButton) {
      testColEffectButton.onClick.AddListener(() => TestColEffect());
    }
    if (testBombEffectButton) {
      testBombEffectButton.onClick.AddListener(() => TestBombEffect());
    }
    if (testRainbowEffectButton) {
      testRainbowEffectButton.onClick.AddListener(() => TestRainbowEffect());
    }
    if (testWaveEffectButton) {
      testWaveEffectButton.onClick.AddListener(() => TestWaveEffect());
    }
    if (simpleTestButton) {
      simpleTestButton.onClick.AddListener(() => SimpleTest());
    }
  }

  void SimpleTest() {
    if (boardView == null) {
      Debug.LogError("[Demo] BoardView is null!");
      return;
    }
    
    Debug.Log("[Demo] Running simple test...");
    
    // Call one of the new test methods
    boardView.TestAllSpecialEffects();
  }

  void TestRowEffect() {
    if (boardView == null) return;
    
    // Simulate a row special being created at position (2, 2)
    int[] specialIndices = { 2 * boardView.Width + 2 }; // Convert (2,2) to index
    int[] removedIndices = { 0, 1, 3, 4 }; // Some tiles being removed
    
    boardView.PlaySpecialTileEffects(removedIndices, specialIndices, 1);
    Debug.Log("[Demo] Testing Row Effect");
  }

  void TestColEffect() {
    if (boardView == null) return;
    
    // Simulate a column special being created at position (1, 1)
    int[] specialIndices = { 1 * boardView.Width + 1 }; // Convert (1,1) to index
    int[] removedIndices = { 5, 6, 7, 8 }; // Some tiles being removed
    
    boardView.PlaySpecialTileEffects(removedIndices, specialIndices, 1);
    Debug.Log("[Demo] Testing Column Effect");
  }

  void TestBombEffect() {
    if (boardView == null) return;
    
    // Simulate a bomb being created at position (3, 3)
    int[] specialIndices = { 3 * boardView.Width + 3 }; // Convert (3,3) to index
    int[] removedIndices = { 10, 11, 12, 13, 14 }; // Some tiles being removed
    
    boardView.PlaySpecialTileEffects(removedIndices, specialIndices, 1);
    Debug.Log("[Demo] Testing Bomb Effect");
  }

  void TestRainbowEffect() {
    if (boardView == null) return;
    
    // Simulate a rainbow being created at position (0, 0)
    int[] specialIndices = { 0 * boardView.Width + 0 }; // Convert (0,0) to index
    int[] removedIndices = { 15, 16, 17, 18, 19 }; // Some tiles being removed
    
    boardView.PlaySpecialTileEffects(removedIndices, specialIndices, 1);
    Debug.Log("[Demo] Testing Rainbow Effect");
  }

  void TestWaveEffect() {
    if (boardView == null) return;
    
    // Test the simple wave effect
    boardView.TriggerWaveEffects(2, 8, 3);
    Debug.Log("[Demo] Testing Wave Effect");
  }
}
