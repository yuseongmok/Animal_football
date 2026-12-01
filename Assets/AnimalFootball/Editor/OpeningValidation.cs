using System;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class OpeningValidation
    {
        public static void Build()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);
            var f=a.GetComponent<ArenaFrontEnd>();f.Show(FrontScreen.Opening);
            var presentation=new OpeningPresentation(f);
            presentation.Render(1.6f);ArenaValidation.CaptureRuntime(a,"Opening-Action");
            presentation.Render(3.3f);ArenaValidation.CaptureRuntime(a,"Opening-Impact");
            presentation.Render(4.6f);ArenaValidation.CaptureRuntime(a,"Opening-Title");
            if(!f.prompt.gameObject.activeInHierarchy||f.skip.gameObject.activeSelf||f.openingBall.gameObject.activeSelf)throw new Exception("Title state invalid");
            if(!f.continueButton.gameObject.activeInHierarchy)throw new Exception("Tap target missing");
            presentation.Render(0);if(f.prompt.gameObject.activeInHierarchy||!f.skip.gameObject.activeSelf)throw new Exception("Intro reset invalid");
            Debug.Log("OPENING_VALIDATION_PASS: action, impact, title, skip visibility, reset");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();
        }
    }
}
