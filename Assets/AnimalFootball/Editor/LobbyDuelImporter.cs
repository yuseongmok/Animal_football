using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 public sealed class LobbyDuelImporter:AssetPostprocessor {
  void OnPreprocessTexture(){if(!assetPath.EndsWith("/match-duel-v1.png")&&!assetPath.EndsWith("/friendly-badges-v1.png")&&!assetPath.EndsWith("/club-merch-v2.png")&&!assetPath.EndsWith("/scout-capsule-v2.png")&&!assetPath.EndsWith("/club-controls-v3.png")&&!assetPath.EndsWith("/roster-cards-v1.png")&&!assetPath.EndsWith("/mail-gifts-v1.png")&&!assetPath.EndsWith("/recruit-stage-v1.png"))return;
   var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=assetPath.Contains("recruit-stage")?512:assetPath.Contains("mail-gifts")?512:assetPath.Contains("roster-cards")?1024:assetPath.Contains("club-controls")?2048:assetPath.Contains("club-merch")?1024:assetPath.Contains("friendly-badges")?128:512;t.textureCompression=TextureImporterCompression.CompressedHQ;t.filterMode=FilterMode.Bilinear;
  }
 }
}





