using BepInEx;
using HarmonyLib;
using UnityEngine;
using System.Reflection;

namespace PayByCardMod
{
    [BepInPlugin("mato.paybycard", "PayByCard", "1.0.0")]
    public sealed class PayByCard : BaseUnityPlugin
    {
        private void Awake() => new Harmony("mato.paybycard").PatchAll();
    }

    [HarmonyPatch(typeof(Customer), "DoPayment")]
    internal static class Customer_DoPayment_Patch
    {
        private static void Prefix(ref bool viaCreditCard) => viaCreditCard = true;

        private static void Postfix(Customer __instance)
        {
            if (!__instance.gameObject.GetComponent<CardCleanup>())
                __instance.gameObject.AddComponent<CardCleanup>().Init(__instance);
        }
    }

    [HarmonyPatch(typeof(Checkout), "ChangeState")]
    internal static class Checkout_ChangeState_Patch
    {
        private static void Prefix(ref Checkout.State newState)
        {
            if (newState == Checkout.State.CUSTOMER_HANDING_CASH)
                newState = Checkout.State.CUSTOMER_HANDING_CARD;
            if (newState == Checkout.State.PAYMENT_CASH)
                newState = Checkout.State.PAYMENT_CREDIT_CARD;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class CardCleanup : MonoBehaviour
    {
        private FieldInfo _fiCard, _fiHanding;
        private object _cust;

        public void Init(Customer c)
        {
            _cust = c;
            var t = c.GetType();
            _fiCard = t.GetField("m_PaymentCard", BindingFlags.NonPublic | BindingFlags.Instance);
            _fiHanding = t.GetField("m_HandingPayment", BindingFlags.NonPublic | BindingFlags.Instance);
        }

        private void Update()
        {
            if (_cust == null || _fiCard == null || _fiHanding == null) { Destroy(this); return; }

            var card = _fiCard.GetValue(_cust) as GameObject;
            bool handing = (bool)_fiHanding.GetValue(_cust);

            if (!handing && card != null)
            {
                Destroy(card);
                _fiCard.SetValue(_cust, null);
                Destroy(this);
            }
        }
    }
}