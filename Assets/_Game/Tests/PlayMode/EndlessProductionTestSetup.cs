using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using OneStrokeDemon.Actors;
using OneStrokeDemon.Bootstrap;
using OneStrokeDemon.Core;
using OneStrokeDemon.Levels;
using UnityEngine;

namespace OneStrokeDemon.Tests.PlayMode
{
    /// <summary>旧弹体/场域专项测试只跳过无关前序遭遇，目标仍由正式导演出生并自然入场。</summary>
    internal static class EndlessProductionTestSetup
    {
        public static void AdvanceToTemplate(ProductionBattleSession session, string templateId)
        {
            var driver=Private<MonoBehaviour>(session,"driver");bool enabled=driver.enabled;driver.enabled=false;
            var world=Private<ProductionBattleWorld>(session,"world");
            var battle=Private<BattleFlowCoordinator>(session,"battle");
            var active=Private<IDictionary>(world,"active");var ids=new List<long>();
            session.SetApplicationPaused(false);session.SetApplicationFocus(true);
            try
            {
                for(int step=0;step<3000&&session.EndlessSnapshot.LastTemplateId!=templateId;step++)
                {
                    ids.Clear();foreach(object id in active.Keys)ids.Add((long)id);
                    foreach(long id in ids){battle.NotifyEnemyRemoved(id);world.Release(id,PoolReleaseReason.Manual);}
                    session.Advance(.05f);
                }
                Assert.That(session.EndlessSnapshot.LastTemplateId,Is.EqualTo(templateId));
            }
            finally{driver.enabled=enabled;}
        }
        private static T Private<T>(object owner,string name)=>(T)owner.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);
    }
}
