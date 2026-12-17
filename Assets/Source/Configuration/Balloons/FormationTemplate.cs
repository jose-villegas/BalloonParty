using System;
using System.Collections.Generic;
using UnityEngine;

namespace BalloonParty.Configuration.Balloons
{
    /// <summary>
    ///     A set of formations that stand together, and when it may be picked: where, from and to which level, and
    ///     its share among the templates that match (@ref plan_formation_catalog). Its parts are planned on the
    ///     board in the order listed, so the hardest to place come first.
    /// </summary>
    [Serializable]
    public sealed class FormationTemplate
    {
        [SerializeField] private string _name;
        [SerializeField] private FormationPart[] _parts = Array.Empty<FormationPart>();
        [SerializeField] private FormationScenarios _scenarios = FormationScenarios.Sky | FormationScenarios.Water;

        [SerializeField] [Min(1)] private int _fromLevel = 1;

        [Tooltip("The last level it is dealt on; 0 for no end.")]
        [SerializeField] [Min(0)] private int _toLevel;

        [SerializeField] [Min(0f)] private float _weight = 1f;

        internal string Name => _name;
        internal IReadOnlyList<FormationPart> Parts => _parts;
        internal FormationScenarios Scenarios => _scenarios;
        internal int FromLevel => _fromLevel;
        internal int ToLevel => _toLevel;
        internal float Weight => _weight;

        /// <summary>The members all its parts take together, a bend's corner included.</summary>
        internal int Total
        {
            get
            {
                var total = 0;
                for (var i = 0; i < _parts.Length; i++)
                {
                    total += _parts[i].Members;
                    if (_parts[i].Joined && i > 0 && _parts[i - 1].Shape != _parts[i].Shape)
                    {
                        total += FormationPart.BendMembers;
                    }
                }

                return total;
            }
        }

        /// <summary>Whether any of its parts walks or turns (<see cref="FormationPart.Moves" />).</summary>
        internal bool Moves
        {
            get
            {
                for (var i = 0; i < _parts.Length; i++)
                {
                    if (_parts[i].Moves)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // Unity builds an entry added in the inspector through this, so it starts with the fields' defaults.
        private FormationTemplate()
        {
        }

        internal FormationTemplate(
            string name, FormationScenarios scenarios, int fromLevel, float weight, params FormationPart[] parts)
        {
            _name = name;
            _scenarios = scenarios;
            _fromLevel = fromLevel;
            _weight = weight;
            _parts = parts;
        }

        internal bool DealtOn(int level)
        {
            return level >= _fromLevel && (_toLevel <= 0 || level <= _toLevel);
        }
    }
}
