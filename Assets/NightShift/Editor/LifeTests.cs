using System;
public static class LifeTests {
    public static void Run(){
        var worker=new Resident();
        var fighter=new Resident{skill=2};
        for(int i=0;i<18;i++){
            worker.Do(worker.energy<25?2:worker.food<15?1:0);
            fighter.Do(5);
        }
        if(worker.Rank!=2||worker.cash<=120||worker.wins+worker.losses!=0)
            throw new Exception("Independent worker progression");
        if(fighter.work!=0||fighter.cash!=810||fighter.xp!=630||fighter.Day!=7)
            throw new Exception("Independent fighter progression");
        var friend=new Resident{skill=1};
        friend.Do(3);friend.Do(3);
        if(friend.bond!=4||friend.cash!=145)throw new Exception("Referral");
    }
}
