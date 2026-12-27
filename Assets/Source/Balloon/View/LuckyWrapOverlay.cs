using BalloonParty.Balloon.Model;
using BalloonParty.Configuration.Balloons;
using DG.Tweening;
using UnityEngine;

namespace BalloonParty.Balloon.View
{
    internal sealed class LuckyWrapOverlay : MonoBehaviour
    {
        private static readonly ParticleSystem.Particle[] Seeds = new ParticleSystem.Particle[6];

        private ILuckyWrapSettings _settings;
        private SpriteRenderer _foil;
        private ParticleSystem _silver;
        private ParticleSystem _gold;
        private ParticleSystem _inside;
        private ParticleSystemRenderer _particleRenderer;

        internal static LuckyWrapOverlay Create(Transform pivot, Collider2D collider, ILuckyWrapSettings settings,
            int sortingLayer)
        {
            // Sliced armour sprites and the cluster's procedural bubbles have no useful texture bounds.
            var child = new GameObject("Foil") { layer = pivot.gameObject.layer };
            child.transform.SetParent(pivot, false);
            child.transform.localPosition = collider.offset;
            child.transform.localScale = Vector3.one * (collider is CircleCollider2D circle ? circle.radius * 2f : 1f);
            var overlay = child.AddComponent<LuckyWrapOverlay>();
            overlay._settings = settings;
            overlay._foil = child.AddComponent<SpriteRenderer>();
            overlay._foil.sharedMaterial = settings.Foil;
            overlay._foil.sortingLayerID = sortingLayer;
            return overlay;
        }

        internal void Show(WrapTier tier, Vector2 travel)
        {
            Hide();
            var gold = tier == WrapTier.Gold;
            var animate = travel.sqrMagnitude > 0f;
            _foil.sprite = gold ? _settings.Gold : _settings.Silver;
            _foil.enabled = true;
            // Both the winding and the flecks arrive on the side facing the gift. Pack the local
            // travel direction into GB so all the balloons can share a material.
            var direction = transform.InverseTransformDirection(travel.normalized);
            _foil.color = new Color(gold ? 1f : 0f, direction.x * 0.5f + 0.5f, direction.y * 0.5f + 0.5f,
                animate ? 0f : 1f);
            if (animate)
            {
                _foil.DOFade(1f, _settings.WindSeconds).SetEase(Ease.OutQuad);
            }

            var source = gold ? _settings.GoldParticles : _settings.SilverParticles;
            _inside = gold ? (_gold ??= Instantiate(source, transform)) : (_silver ??= Instantiate(source, transform));
            _particleRenderer = _inside.GetComponent<ParticleSystemRenderer>();
            var main = _inside.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            _inside.transform.localScale = Vector3.one / transform.localScale.x;
            _inside.gameObject.SetActive(true);
            _inside.Play();
            var center = source.transform.localPosition / transform.localScale.x;
            _inside.transform.localPosition = center;
            if (animate)
            {
                CatchParticles(gold, direction, center);
            }
        }

        internal void Sort(int particleOrder, int foilOrder)
        {
            _foil.sortingOrder = foilOrder;
            _particleRenderer.sortingLayerID = _foil.sortingLayerID;
            _particleRenderer.sortingOrder = particleOrder;
        }

        internal void Tint(Color color)
        {
            if (_inside != null)
            {
                var main = _inside.main;
                main.startColor = color;
            }
        }

        internal void Hide()
        {
            _foil.DOKill();
            _foil.enabled = false;
            if (_inside != null)
            {
                _inside.transform.DOKill();
                _inside.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _inside.gameObject.SetActive(false);
                _inside = null;
            }
        }

        private void CatchParticles(bool gold, Vector3 direction, Vector3 center)
        {
            // The original emitters grow from zero over several seconds. Start the arriving flecks partway
            // through that curve, then let them join the same orbit as the ones born inside the balloon.
            var tangent = new Vector3(-direction.y, direction.x);
            _inside.transform.localPosition = -direction * 0.5f;
            _inside.transform.DOLocalMove(center, _settings.WindSeconds * 1.8f).SetEase(Ease.OutQuad);
            _inside.Emit(gold ? Seeds.Length : Seeds.Length / 2);
            var count = _inside.GetParticles(Seeds);
            for (var i = 0; i < count; i++)
            {
                var across = (i + 0.5f) * 2f / count - 1f;
                var inset = across * across * 0.06f + (i % 2 == 0 ? 0.025f : -0.025f);
                Seeds[i].position = tangent * (across * 0.15f) + direction * inset;
                Seeds[i].velocity *= 0.5f;
                Seeds[i].startSize *= 0.55f;
                Seeds[i].startColor = gold ? new Color(1f, 0.84f, 0.36f) : new Color(0.82f, 0.94f, 1f);
                Seeds[i].remainingLifetime = Seeds[i].startLifetime * (0.32f + 0.36f * i / count);
            }

            _inside.SetParticles(Seeds, count);
        }
    }
}
