using System.Collections;
using System.Linq;
using Cloudora.Services;
using Cloudora.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace Cloudora.Tests.Editor
{
    public class AudioSettingsTests
    {
        [Test]
        public void MusicAndEffectsHaveSeparateSwitches()
        {
            var host=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));bool sound=true,music=true;
            try
            {
                var menu=MainMenuController.Create(host.GetComponent<Canvas>(),"green-valley",21,null,()=>sound,v=>sound=v,()=>true,_=>{},null,()=>music,v=>music=v);
                menu.ShowSettings();
                var card=menu.transform.Find("Settings/Card");
                var labels=card.GetComponentsInChildren<Text>().Select(t=>t.text).ToArray();
                Assert.That(labels,Does.Contain("SES").And.Contain("Müzik").And.Contain("Ses Efektleri").And.Contain("Titreşim").And.Contain("Azaltılmış Hareket"));
                var switches=card.GetComponentsInChildren<Button>().Where(b=>((RectTransform)b.transform).sizeDelta==new Vector2(48,28)).ToArray();
                Assert.That(switches.Length,Is.EqualTo(4));
                switches[0].onClick.Invoke();Assert.That(music,Is.False);Assert.That(sound,Is.True);
                switches[1].onClick.Invoke();Assert.That(music,Is.False);Assert.That(sound,Is.False);
                switches[0].onClick.Invoke();Assert.That(music,Is.True);Assert.That(sound,Is.False);
            }
            finally{Object.DestroyImmediate(host);foreach(var splash in Object.FindObjectsByType<OpeningSplash>(FindObjectsSortMode.None))Object.DestroyImmediate(splash.gameObject);}
        }

        [UnityTest]
        public IEnumerator MusicLoopsAndItsSwitchDoesNotTouchEffects()
        {
            yield return new EnterPlayMode();
            int music=PlayerPrefs.GetInt("cloudora.music",1),sound=PlayerPrefs.GetInt("cloudora.sound",1);
            GameObject host=null;
            try
            {
                PlayerPrefs.SetInt("cloudora.music",1);PlayerPrefs.SetInt("cloudora.sound",1);
                host=new GameObject("Audio");var feedback=host.AddComponent<GameFeedbackService>();
                var source=host.GetComponents<AudioSource>().Single(s=>s.loop);
                Assert.That(source.clip,Is.Not.Null);Assert.That(source.clip.length,Is.GreaterThan(100f));Assert.That(source.isPlaying,Is.True);
                feedback.MusicEnabled=false;Assert.That(source.isPlaying,Is.False);Assert.That(feedback.SoundEnabled,Is.True);
                feedback.MusicEnabled=true;Assert.That(source.isPlaying,Is.True);
                feedback.SoundEnabled=false;Assert.That(source.isPlaying,Is.True);Assert.That(feedback.MusicEnabled,Is.True);
                source.time=source.clip.length-.3f;float end=Time.realtimeSinceStartup+1f;while(Time.realtimeSinceStartup<end)yield return null;
                Assert.That(source.isPlaying,Is.True);Assert.That(source.time,Is.LessThan(5f));
            }
            finally{PlayerPrefs.SetInt("cloudora.music",music);PlayerPrefs.SetInt("cloudora.sound",sound);if(host)Object.Destroy(host);}
            yield return new ExitPlayMode();
        }
    }
}
