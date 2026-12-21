using System;
using System.Collections.Generic;

namespace Braxhorn.Paliwa
{
    // Kwoty w groszach. Ilość paliwa w setnych litra, energia w setnych kWh.
    [Serializable]
    public sealed class BraxhornTill
    {
        public int tank=1200, capacity=5500, charge=1100, maxCharge=7200;
        public int fuelDue, receipts, wash=12, cabin=9, pressure=180;
        public int[] basket=new int[Goods.Length], owned=new int[Goods.Length], stock=new int[Goods.Length];
        public BraxhornTill(){Restock();}
        public string fuel="";
        public int[] prices={649,689,659};
        public static readonly string[] Fuels={"95","98","ON"};
        // Nazwy z produktów R1. Kwoty wyłącznie dla symulacji, do zastąpienia stawkami projektu.
        public const int Brew=5;
        public static readonly string[] Goods={
            "BRAXHORN Woda niegazowana 1,5 l",
            "BRAXHORN Woda gazowana 1,5 l",
            "BRAXHORN Chipsy solone 150 g",
            "BRAXHORN Chipsy paprykowe 150 g",
            "BRAXHORN Baton 55 g",
            "Parzenie kawy BRAXHORN",
            "BRAXHORN Wafle 160 g",
            "BRAXHORN Herbatniki 200 g",
            "BRAXHORN Kawa ziarnista 500 g",
            "BRAXHORN Cola 330 ml",
            "BRAXHORN Cola 1 l",
            "BRAXHORN Napój energetyczny 500 ml",
            "BRAXHORN Mleko czekoladowe 1 l",
            "BRAXHORN Zero bez cukru",
            "BRAXHORN ISO izotonik",
            "BRAXHORN Power Energy Drink",
            "WAWER Woda niegazowana",
            "WAWER Woda gazowana",
            "WAWER Tonik gorzki"
        };
        public static readonly int[] Rates={450,450,650,650,590,990,790,790,1490,450,650,790,650,450,650,790,450,450,650};
        static readonly Dictionary<string,int[]> Offers = new Dictionary<string,int[]> {
            {"Regal_0", new int[]{2,3}},
            {"Regal_1", new int[]{4,6,7}},
            {"Chlodnia_1", new int[]{0,1,16,17,18,12}},
            {"Chlodnia_2", new int[]{9,10,11,13,14,15}},
            {"Piekarnia", new int[]{7,6,4,8}},
            {"Ekspres", new int[]{5}}
        };
        public static int OptionCount(string id){
            int[] list;
            return id!=null && Offers.TryGetValue(id,out list) ? list.Length : 0;
        }
        public static int ProductAt(string id,int option){
            if(option<0||option>=OptionCount(id))return -1;
            return Offers[id][option];
        }
        public string Receipt(){
            var lines=new List<string>();
            if(fuelDue>0)lines.Add(fuel+" • "+(fuelDue/100m).ToString("F2")+" zł");
            for(int i=0;i<Goods.Length;i++)
                if(basket[i]>0)lines.Add(Goods[i]+" × "+basket[i]+"    "+((basket[i]*Rates[i])/100m).ToString("F2")+" zł");
            return string.Join("\n",lines);
        }
        public int Total {get { int total=fuelDue;for(int i=0;i<Goods.Length;i++)total+=basket[i]*Rates[i];return total; }}
        // Tryb testowy MM127. Kasa liczy rachunki i wydaje towar bez obciążenia salda.
        public int Available {get {return int.MaxValue-Total;}}
        public static int Cost(int amount,int rate) => checked((int)(((long)amount*rate+50)/100));
        public int Fill(int grade,int amount)
        {
            if(grade<0 || grade>=3 || amount<=0 || prices[grade]<=0)return 0;
            if(tank>0 && fuel!="" && fuel!=Fuels[grade])return 0;
            int units=Math.Min(amount,capacity-tank);
            if(units<=0)return 0;
            int cost=Cost(units,prices[grade]);
            if(cost>Available || cost<=0)return 0;
            tank+=units;fuelDue+=cost;fuel=Fuels[grade];return units;
        }
        public bool Put(int index)
        {
            if(index<0||index>=Goods.Length||Rates[index]<=0||stock[index]<1||Rates[index]>Available)return false;
            stock[index]--;basket[index]++;return true;
        }
        public void ReturnGoods(){for(int i=0;i<Goods.Length;i++){stock[i]+=basket[i];basket[i]=0;}}
        public bool Checkout()
        {
            int cost=Total;
            if(cost<=0)return false;
            for(int i=0;i<Goods.Length;i++){owned[i]+=basket[i];basket[i]=0;}
            fuelDue=0;receipts++;return true;
        }
        public bool Service(string kind)
        {
            int price,units=0;
            switch(kind){
                case "EV":
                    units=Math.Min(1000,maxCharge-charge);
                    if(units<=0)return false;
                    price=Cost(units,219);break;
                case "automatic_wash":price=2900;break;
                case "pressure_wash":price=1200;break;
                case "vacuum":price=500;break;
                case "air":pressure=240;return true;
                default:return false;
            }
            if(price>Available)return false;
            if(kind=="EV")charge+=units;
            else if(kind=="vacuum")cabin=100;
            else wash=100;
            return true;
        }
        public void Restock(){for(int k=0;k<Goods.Length;k++)stock[k]=Math.Max(0,12-basket[k]);}
    }
}
