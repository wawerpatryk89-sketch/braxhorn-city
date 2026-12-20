using System;
using System.Globalization;
using UnityEngine;

namespace Braxhorn.Wawer {
    // Both game ledgers are owned by the city. Only the in-flight intent belongs to K01.
    public sealed class WymianaSalda {
        const string Journal="braxhorn_wawer_k01_intent_v1";
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        static bool busy;
        public bool Buy {get;private set;}
        public bool Pending {get;private set;}
        public int Qty {get;private set;}
        public long Cash {get;private set;}
        public int Chips {get;private set;}
        public long AfterCash {get {return Buy?Cash-Qty:Cash+Qty;}}
        public int AfterChips {get {return Buy?Chips+Qty:Chips-Qty;}}
        public string Error {get;private set;}="";
        static long Money {get {return BraxPortfel.Stan;}}
        static int Balance {get {return BraxChampionsKasyno.Kredyt;}}
        static int Limit(bool buy,long cash,int chips){
            if(cash<0||chips<0)return 0;
            return (int)(buy?Math.Min(cash,int.MaxValue-chips):Math.Min(long.MaxValue-cash,chips));
        }
        public static int Max(bool buy){return Limit(buy,Money,Balance);}
        public static string Format(long n){return n.ToString("N0",Inv).Replace(',',' ');}
        public void Cancel(){Pending=false;Error="";}
        bool Fail(string s){Pending=false;Error=s;return false;}
        public bool Review(bool buy,long amount){
            Cancel();
            if(busy||PlayerPrefs.GetString(Journal,"")!="")return Fail("Sprawdź poprzednią wymianę");
            Cash=Money;Chips=Balance;Buy=buy;
            if(amount<1)return Fail("Podaj dodatnią kwotę");
            if(amount>(buy?Cash:Chips))return Fail(buy?"Brak gotówki":"Brak żetonów");
            if(amount>Limit(buy,Cash,Chips))return Fail("Przekroczony limit salda");
            Qty=(int)amount;Pending=true;return true;
        }
        bool Same(long cash,int chips){return Money==cash && Balance==chips;}
        static void Clear(){PlayerPrefs.DeleteKey(Journal);PlayerPrefs.Save();}
        void Credit(){
            if(Buy)BraxChampionsKasyno.Wplac(Qty);
            else BraxPortfel.Wplac(Qty,"K01 · wymiana żetonów w kasynie Wawer");
        }
        public bool Confirm(){
            if(!Pending||busy)return false;
            Pending=false;
            if(!Same(Cash,Chips)||PlayerPrefs.GetString(Journal,"")!="")return Fail("Saldo się zmieniło. Sprawdź kwotę");
            busy=true;
            try{
                // Zaplac and Wydaj each persist PlayerPrefs. The intent travels with the debit.
                PlayerPrefs.SetString(Journal,string.Format(Inv,"{0}|{1}|{2}|{3}",Buy?"B":"S",Cash,Chips,Qty));
                bool ok=Buy?BraxPortfel.Zaplac(Qty,"K01 · zakup żetonów w kasynie Wawer"):BraxChampionsKasyno.Wydaj(Qty);
                if(!ok){Clear();return Fail("Odmowa obciążenia");}
                if(!Same(Buy?AfterCash:Cash,Buy?Chips:AfterChips))return Fail("Sprawdź historię portfela");
                Credit();
                if(!Same(AfterCash,AfterChips))return Fail("Sprawdź historię portfela");
                Clear();return true;
            }catch(Exception e){Debug.LogException(e);return Fail("Błąd zapisu. Sprawdź saldo");}
            finally{busy=false;}
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Recover(){
            if(busy)return;
            var data=PlayerPrefs.GetString(Journal,"");if(data=="")return;
            busy=true;
            try{
                string[] p=data.Split('|');
                long c;int z,q;
                if(p.Length!=4||(p[0]!="B"&&p[0]!="S")||!long.TryParse(p[1],NumberStyles.None,Inv,out c)
                    ||!int.TryParse(p[2],NumberStyles.None,Inv,out z)||!int.TryParse(p[3],NumberStyles.None,Inv,out q)
                    ||q<1||q>Limit(p[0]=="B",c,z)){Debug.LogError("K01 · uszkodzony zapis");return;}
                var a=new WymianaSalda{Cash=c,Chips=z,Qty=q,Buy=p[0]=="B"};
                if(a.Same(c,z)||a.Same(a.AfterCash,a.AfterChips)){Clear();return;}
                if(a.Same(a.Buy?a.AfterCash:c,a.Buy?z:a.AfterChips)){
                    a.Credit();
                    if(a.Same(a.AfterCash,a.AfterChips)){Clear();return;}
                }
                Debug.LogError("K01 · niezgodne saldo. Zablokowano ponowną wymianę");
            }catch(Exception e){Debug.LogException(e);}
            finally{busy=false;}
        }
    }
}
