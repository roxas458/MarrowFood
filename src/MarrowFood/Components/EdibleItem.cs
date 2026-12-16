using System;
using MelonLoader;
using MarrowFood.Core;
using UnityEngine;
using MarrowFood.Systems;

namespace MarrowFood.Components
{
    [RegisterTypeInIl2Cpp]
    public sealed class EdibleItem : MonoBehaviour
    {
        public EdibleItem(IntPtr ptr) : base(ptr) { }
        private BiteState state;
        private GameObject[] stages;
        private Transform anchor;
        private Rigidbody body;
        private AudioSource bite;
        private ParticleSystem crumbs;
        private float originalMass;
        private bool near, ready;

        internal bool Prepare()
        {
            if (ready) return true;
            var marker = transform.Find("MF_Food_v1");
            if (marker == null) return false;
            body = GetComponent<Rigidbody>();
            anchor = marker.Find("BitePoint");
            var effects = marker.Find("Effects");
            var visuals = marker.Find("Stages");
            if (body == null || anchor == null || effects == null || visuals == null) return false;
            stages = new GameObject[FoodRules.Bites];
            for (int i=0; i<stages.Length; i++)
            {
                var stage = visuals.Find("Stage" + i);
                if (stage == null) return false;
                stages[i] = stage.gameObject;
            }
            bite = effects.GetComponent<AudioSource>();
            crumbs = effects.GetComponent<ParticleSystem>();
            originalMass = body.mass;
            ready = true;
            ResetFood();
            return true;
        }

        private void ResetFood()
        {
            state = new BiteState(FoodRules.Bites);
            near = false;
            body.mass = originalMass;
            ShowStage();
        }
        internal void OnFreshSpawn() { if(ready)ResetFood(); }
        private void OnEnable() { if (ready && !PoolLifecycle.Installed) ResetFood(); }
        private void OnDisable()
        {
            if(bite!=null)bite.Stop();
            if(crumbs!=null)crumbs.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        private void ShowStage()
        {
            for (int i=0; i<stages.Length; i++)
                stages[i].SetActive(i == state.Stage);
        }

        internal void Sample(Vector3 mouth, float scale, float dt)
        {
            if (!ready || state.Remaining == 0) return;
            float radius = (float)FoodRules.MouthRadius(scale, near);
            near = (anchor.position-mouth).sqrMagnitude <= radius*radius;
            if (!state.Step(true, near, dt)) return;
            ShowStage();
            body.mass = (float)FoodRules.RemainingMass(originalMass, state.Remaining, state.Total);
            if (bite != null) bite.Play();
            if (crumbs != null) crumbs.Emit(10);
        }

        internal void Release()
        {
            if (!ready) return;
            near = false;
            // Release rearms approach, but does not erase the cooldown.
            state.Step(false, false, 0);
            // Do not destroy an object while the game's grip still owns it.
            // Temporary inactive root: pool-return integration needs SDK validation.
            if (state.Remaining == 0 && !PoolLifecycle.TryDespawn(gameObject)) gameObject.SetActive(false);
        }
    }
}