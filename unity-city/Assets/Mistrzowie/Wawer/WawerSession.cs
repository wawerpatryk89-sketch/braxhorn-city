using System;
namespace Braxhorn.Wawer {
public interface IWawerChips {
    int Balance { get; }
    bool Spend(int amount);
    void Credit(int amount);
}
public sealed partial class WawerRound {
    // All writable buffers belong to the candidate, including the PRNG state.
    internal WawerRound Copy() {
        var q=(WawerRound)MemberwiseClone();
        q.deck=(int[])deck.Clone();q.hole=(int[])hole.Clone();q.board=(int[])board.Clone();
        q.bets=(int[])bets.Clone();q.street=(int[])street.Clone();q.scores=(int[])scores.Clone();
        q.flags=(int[])flags.Clone();q.pending=(int[])pending.Clone();q.awards=(int[])awards.Clone();
        q.actedAt=(int[])actedAt.Clone();q.lastAction=(int[])lastAction.Clone();
        q.rankCount=(int[])rankCount.Clone();q.suits=(int[])suits.Clone();q.seven=(int[])seven.Clone();
        q.draw=(int[])draw.Clone();q.sizes=(int[])sizes.Clone();q.wager=(int[])wager.Clone();
        q.reels=(int[])reels.Clone();q.wins=(int[])wins.Clone();q.order=(int[])order.Clone();
        return q;
    }
}
public sealed class WawerSession {
    readonly IWawerChips wallet;
    public WawerRound State { get; private set; }
    bool applying;
    public WawerSession(int kind,int seed,IWawerChips chips) {
        wallet=chips;State=new WawerRound();State.Init(kind,chips.Balance,seed);
    }
    // Unity main thread. Spend and Credit are the only paths to the city's chip ledger.
    public bool Send(string command,int amount=0,int selection=0) {
        if(applying)return false;
        applying=true;
        try {
            var q=State.Copy();int initial=wallet.Balance;q.bank=initial;
            if(!q.Act(command,amount,selection))return false;
            if(q.lastDebit<0||q.lastPaid<0||q.lastDebit>initial||
               (long)initial-q.lastDebit+q.lastPaid!=q.bank||q.bank<0)return false;
            if(q.lastDebit>0&&!wallet.Spend(q.lastDebit))return false;
            State=q;
            if(q.lastPaid>0)wallet.Credit(q.lastPaid);
            return true;
        } finally { applying=false; }
    }
}
}
