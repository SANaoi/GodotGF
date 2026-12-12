//------------------------------------------------------------
// Game Framework - Godot port
// Copyright ﾂｩ 2013-2021 Jiang Yin (original Game Framework)
// Homepage: https://gameframework.cn/
// Godot adaptation: this repository's contributors, MIT.
//------------------------------------------------------------

using GameFramework;
using GameFramework.Event;
using System;

namespace GodotGameFramework.Runtime
{
    /// <summary>
    /// 莠倶ｻｶ扈・ｻｶ縲・    /// </summary>
    public sealed partial class EventComponent : GameFrameworkComponent
    {
        private IEventManager m_EventManager = null;

        /// <summary>
        /// 闔ｷ蜿紋ｺ倶ｻｶ螟・炊蜃ｽ謨ｰ逧・焚驥上・        /// </summary>
        public int EventHandlerCount
        {
            get
            {
                return m_EventManager.EventHandlerCount;
            }
        }

        /// <summary>
        /// 闔ｷ蜿紋ｺ倶ｻｶ謨ｰ驥上・        /// </summary>
        public int EventCount
        {
            get
            {
                return m_EventManager.EventCount;
            }
        }

        /// <summary>
        /// 闔ｷ蜿紋ｺ倶ｻｶ邂｡逅・勣縲・        /// </summary>
        internal IEventManager EventManager
        {
            get
            {
                return m_EventManager;
            }
        }

        /// <summary>
        /// 闔ｷ蜿匁ｸｸ謌乗｡・楔扈・ｻｶ蛻晏ｧ句喧縲・        /// </summary>
        protected override void OnGameFrameworkComponentInit()
        {
            m_EventManager = GameFrameworkEntry.GetModule<IEventManager>();
            if (m_EventManager == null)
            {
                Log.Fatal("Event manager is invalid.");
                return;
            }
        }

        /// <summary>
        /// 闔ｷ蜿紋ｺ倶ｻｶ螟・炊蜃ｽ謨ｰ逧・焚驥上・        /// </summary>
        /// <param name="id">莠倶ｻｶ邀ｻ蝙狗ｼ門捷縲・/param>
        /// <returns>莠倶ｻｶ螟・炊蜃ｽ謨ｰ逧・焚驥上・/returns>
        public int Count(int id)
        {
            return m_EventManager.Count(id);
        }

        /// <summary>
        /// 譽譟･譏ｯ蜷ｦ蟄伜惠莠倶ｻｶ螟・炊蜃ｽ謨ｰ縲・        /// </summary>
        /// <param name="id">莠倶ｻｶ邀ｻ蝙狗ｼ門捷縲・/param>
        /// <param name="handler">隕∵｣譟･逧・ｺ倶ｻｶ螟・炊蜃ｽ謨ｰ縲・/param>
        /// <returns>譏ｯ蜷ｦ蟄伜惠莠倶ｻｶ螟・炊蜃ｽ謨ｰ縲・/returns>
        public bool Check(int id, EventHandler<GameEventArgs> handler)
        {
            return m_EventManager.Check(id, handler);
        }

        /// <summary>
        /// 隶｢髦・ｺ倶ｻｶ螟・炊蝗櫁ｰ・・謨ｰ縲・        /// </summary>
        /// <param name="id">莠倶ｻｶ邀ｻ蝙狗ｼ門捷縲・/param>
        /// <param name="handler">隕∬ｮ｢髦・噪莠倶ｻｶ螟・炊蝗櫁ｰ・・謨ｰ縲・/param>
        public void Subscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventManager.Subscribe(id, handler);
        }

        /// <summary>
        /// 蜿匁ｶ郁ｮ｢髦・ｺ倶ｻｶ螟・炊蝗櫁ｰ・・謨ｰ縲・        /// </summary>
        /// <param name="id">莠倶ｻｶ邀ｻ蝙狗ｼ門捷縲・/param>
        /// <param name="handler">隕∝叙豸郁ｮ｢髦・噪莠倶ｻｶ螟・炊蝗櫁ｰ・・謨ｰ縲・/param>
        public void Unsubscribe(int id, EventHandler<GameEventArgs> handler)
        {
            m_EventManager.Unsubscribe(id, handler);
        }

        /// <summary>
        /// 隶ｾ鄂ｮ鮟倩ｮ､莠倶ｻｶ螟・炊蜃ｽ謨ｰ縲・        /// </summary>
        /// <param name="handler">隕∬ｮｾ鄂ｮ逧・ｻ倩ｮ､莠倶ｻｶ螟・炊蜃ｽ謨ｰ縲・/param>
        public void SetDefaultHandler(EventHandler<GameEventArgs> handler)
        {
            m_EventManager.SetDefaultHandler(handler);
        }

        /// <summary>
        /// 謚帛・莠倶ｻｶ・瑚ｿ吩ｸｪ謫堺ｽ懈弍郤ｿ遞句ｮ牙・逧・ｼ悟叉菴ｿ荳榊惠荳ｻ郤ｿ遞倶ｸｭ謚帛・・御ｹ溷庄菫晁ｯ∝惠荳ｻ郤ｿ遞倶ｸｭ蝗櫁ｰ・ｺ倶ｻｶ螟・炊蜃ｽ謨ｰ・御ｽ・ｺ倶ｻｶ莨壼惠謚帛・蜷守噪荳倶ｸ蟶ｧ蛻・書縲・        /// </summary>
        /// <param name="sender">莠倶ｻｶ蜿鷹∬・・/param>
        /// <param name="e">莠倶ｻｶ蜀・ｮｹ縲・/param>
        public void Fire(object sender, GameEventArgs e)
        {
            m_EventManager.Fire(sender, e);
        }

        /// <summary>
        /// 謚帛・莠倶ｻｶ遶句叉讓｡蠑擾ｼ瑚ｿ吩ｸｪ謫堺ｽ應ｸ肴弍郤ｿ遞句ｮ牙・逧・ｼ御ｺ倶ｻｶ莨夂ｫ句綾蛻・書縲・        /// </summary>
        /// <param name="sender">莠倶ｻｶ蜿鷹∬・・/param>
        /// <param name="e">莠倶ｻｶ蜀・ｮｹ縲・/param>
        public void FireNow(object sender, GameEventArgs e)
        {
            m_EventManager.FireNow(sender, e);
        }
    }
}

