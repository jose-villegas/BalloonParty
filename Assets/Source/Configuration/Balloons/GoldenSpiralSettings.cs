using System;
using BalloonParty.Shared;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    [Serializable]
    public sealed class GoldenSpiralSettings
    {
        [SerializeField, Range(3, 8)] private int _tips = 3;
        [Tooltip("Radius of the first two quarter circles. Each subsequent radius is the sum of the previous two.")]
        [SerializeField, Min(0.05f)] private float _firstRadius = 0.18f;
        [Tooltip("Seconds to spiral out by one screen diagonal. Each tip retires after its glow leaves the screen for the last time.")]
        [SerializeField, Min(0.1f)] private float _flightSeconds = 1.48f;
        [SerializeField, Min(0.05f)] private float _smokeSeconds = 0.78f;
        [SerializeField, Min(0.01f)] private float _smokeWidth = 0.32f;
        [SerializeField, Min(0.01f)] private float _tipRadius = 0.105f;
        [SerializeField, Min(0.01f)] private float _lightRadius = 1.1f;
        [SerializeField, Min(0f)] private float _intensity = 3.4f;
        [SerializeField] private Material _material;
        [SerializeField, SortingLayerName] private string _sortingLayerName = "Balloons";
        [SerializeField] private int _sortingOrder = 210;

        public int Tips => _tips;
        public float FirstRadius => _firstRadius;
        public float FlightSeconds => _flightSeconds;
        public float SmokeSeconds => _smokeSeconds;
        public float SmokeWidth => _smokeWidth;
        public float TipRadius => _tipRadius;
        public float LightRadius => _lightRadius;
        public float Intensity => _intensity;
        public Material Material => _material;
        public string SortingLayerName => _sortingLayerName;
        public int SortingOrder => _sortingOrder;
    }
}
