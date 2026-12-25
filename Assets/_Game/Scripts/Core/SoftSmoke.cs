using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Core
{
    /// <summary>Makes a slow column of soft smoke: a vent's steam, or a cloud to hide in.</summary>
    public static class SoftSmoke
    {
        public static ParticleSystem Rise(Transform parent, Material material, float across, float perSecond, Color colour, bool round = false)
        {
            var obj = new GameObject("Steam", typeof(ParticleSystem));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem steam = obj.GetComponent<ParticleSystem>();
            if (Application.isPlaying) steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // its length may not change while it plays
            ParticleSystem.MainModule main = steam.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.7f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = colour;
            main.maxParticles = Mathf.CeilToInt(perSecond * 2.6f) + 2;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // endless shifts the world under it
            ParticleSystem.EmissionModule emission = steam.emission;
            emission.rateOverTime = perSecond;
            ParticleSystem.ShapeModule shape = steam.shape;
            shape.shapeType = round ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Box;
            shape.radius = across * 0.5f;
            shape.scale = round ? new Vector3(1f, 1f, 1f) : new Vector3(across, across, 0.05f);
            if (round)
            {
                main.startSpeed = 0.08f; // a circle sends its smoke outward, so the lift comes from below
                ParticleSystem.VelocityOverLifetimeModule lift = steam.velocityOverLifetime;
                lift.enabled = true;
                lift.space = ParticleSystemSimulationSpace.Local;
                lift.x = lift.y = new ParticleSystem.MinMaxCurve(0f);
                lift.z = new ParticleSystem.MinMaxCurve(0.4f);
            }
            ParticleSystem.SizeOverLifetimeModule size = steam.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.35f));
            ParticleSystem.ColorOverLifetimeModule fade = steam.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer look = obj.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            if (Application.isPlaying) steam.Play();
            return steam;
        }
    }
}
