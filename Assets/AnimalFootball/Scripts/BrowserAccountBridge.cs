using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace AnimalFootball
{
    // Native mobile inputs follow the visible viewport, while authentication stays in ArenaUI.
    [DefaultExecutionOrder(500)]
    public sealed class BrowserAccountBridge : MonoBehaviour
    {
        ArenaFrontEnd front;
        string previous;
        bool captured;
        [Serializable] sealed class View {public string receiver,mode,status;public bool busy;}
        [Serializable] sealed class Submission {public string action,username,password,nickname;}
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int AFAccountView(string json);
#endif
        public void Build(ArenaFrontEnd f){front=f;}
        void LateUpdate()
        {
            if(front==null)return;
            var arena=front.arena;var ui=arena.ui;var profile=arena.network.Profile;
            bool visible=front.Screen==FrontScreen.Account&&!arena.InMatch;
            var identity=ui.GetComponent<IdentityAndMatchIntro>();
            string mode=!visible?"hidden":profile==null?"login":!profile.nicknameSet?"nickname":"hidden";
            string json=JsonUtility.ToJson(new View{receiver=gameObject.name,mode=mode,status=mode=="nickname"?identity.MobileNicknameStatus:ui.AuthStatus,busy=mode=="nickname"?identity.MobileNicknameBusy:!ui.login.interactable});
            if(previous==json)return;previous=json;
#if UNITY_WEBGL && !UNITY_EDITOR
            bool active=AFAccountView(json)!=0;
            if(active&&!captured){WebGLInput.captureAllKeyboardInput=false;captured=true;}
            else if(!active&&captured){WebGLInput.captureAllKeyboardInput=true;captured=false;}
#endif
        }
        public void SubmitMobileAccount(string json)
        {
            if(front==null||front.Screen!=FrontScreen.Account)return;
            Submission data;
            try{data=JsonUtility.FromJson<Submission>(json);}catch{return;}
            if(data==null)return;
            var ui=front.arena.ui;
            if(data.action=="back"){front.ShowTitle();return;}
            if(data.action=="nickname"){ui.GetComponent<IdentityAndMatchIntro>().SubmitMobileNickname(data.nickname??"");return;}
            if(front.arena.network.Profile!=null||!ui.login.interactable)return;
            if(data.action!="login"&&data.action!="register")return;
            ui.username.text=data.username??"";ui.password.text=data.password??"";
            if(data.action=="register")ui.register.onClick.Invoke();else ui.login.onClick.Invoke();
        }
    }
}
