using System;
using BalloonParty.Haptics;
using BalloonParty.Shared.Messages;
using MessagePipe;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;

namespace BalloonParty.Tests.Haptics
{
    [TestFixture]
    public class HeartLossHapticsTests
    {
        [Test]
        public void ALineThatCostsHearts_KnocksOnce_HoweverManyBalloonsItTurnsAway()
        {
            IMessageHandler<WaveDamageMessage> damage = null;
            var subscriber = Substitute.For<ISubscriber<WaveDamageMessage>>();
            subscriber.Subscribe(Arg.Do<IMessageHandler<WaveDamageMessage>>(handler => damage = handler),
                    Arg.Any<MessageHandlerFilter<WaveDamageMessage>[]>())
                .Returns(Substitute.For<IDisposable>());
            var settings = ScriptableObject.CreateInstance<HapticsSettings>();
            var player = Substitute.For<IHapticPlayer>();
            using var haptics = new HeartLossHaptics(subscriber, player, settings);
            haptics.Start();

            damage.Handle(new WaveDamageMessage(1, 6, 6));

            player.Received(1).Play(settings.HeartLoss);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
