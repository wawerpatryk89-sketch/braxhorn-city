using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Braxhorn.Marina
{
    // Data in ship-local metres, Unity axes. The complete file is validated before a scene mutation.
    internal static class BraxPlanPokladow
    {
        internal sealed class Section
        {
            public string name;
            public float[] xyz;
            public int[] indices;
        }
        internal sealed class Room { public int number; public float[] frame; }
        internal sealed class Plan
        {
            public Section[] sections;
            public Room[] rooms;
        }
        static void Check(bool ok)
        {
            if (!ok) throw new InvalidDataException("MM127 • błędny pakiet pokładów V7");
        }
        static byte[] ReadBytes(BinaryReader r,int length)
        {
            byte[] data=r.ReadBytes(length);
            Check(data.Length==length);
            return data;
        }
        static float[] ReadFloats(BinaryReader r,int count)
        {
            var values=new float[count];
            Buffer.BlockCopy(ReadBytes(r,count*4),0,values,0,count*4);
            foreach(float f in values) Check(f>=-120 && f<=120);
            return values;
        }
        public static Plan Read(byte[] data,bool divina)
        {
            using(var stream=new MemoryStream(data,false))
            using(var r=new BinaryReader(stream))
            {
                Check(BitConverter.IsLittleEndian && r.ReadInt32()==127007 && r.ReadInt32()==(divina?1:2));
                int total=r.ReadInt32(); Check(total==(divina?20:34));
                var plan=new Plan { sections=new Section[total] };
                int colliders=0;
                var names=new HashSet<string>();
                for(int j=0;j<total;j++)
                {
                    int length=r.ReadInt32(); Check(length>2 && length<96);
                    string name=Encoding.UTF8.GetString(ReadBytes(r,length));
                    Check(names.Add(name));
                    if(char.IsDigit(name[0])) colliders++;
                    else Check(name.StartsWith("R ",StringComparison.Ordinal) || name.StartsWith("V ",StringComparison.Ordinal));
                    int count=r.ReadInt32(),n=r.ReadInt32();
                    Check(count>2 && count<200000 && n>0 && n%3==0 && n<600000);
                    var sec=new Section {name=name,xyz=ReadFloats(r,count*3),indices=new int[n]};
                    Buffer.BlockCopy(ReadBytes(r,n*4),0,sec.indices,0,n*4);
                    foreach(int k in sec.indices) Check(k>=0 && k<count);
                    plan.sections[j]=sec;
                }
                Check(colliders==9);
                int rooms=r.ReadInt32(); Check(rooms==(divina?28:15));
                plan.rooms=new Room[rooms];
                for(int j=0;j<rooms;j++)
                {
                    int nr=r.ReadInt32(); Check(nr==(!divina && j==14?401:301+j));
                    var frame=ReadFloats(r,6);
                    Check(Math.Abs(frame[1]-frame[4]-.55f)<.02f);
                    plan.rooms[j]=new Room {number=nr,frame=frame};
                }
                Check(r.ReadInt32()==700721 && stream.Position==stream.Length);
                return plan;
            }
        }
        // A door opens before reaching the threshold, with margins on both sides.
        public static bool Open(float normal,float along,float level,float halfWidth,bool wasOpen)
        {
            float margin=wasOpen?.45f:0;
            return Math.Abs(level)<1.50f && Math.Abs(normal)<2.05f+margin && Math.Abs(along)<halfWidth+.78f+margin;
        }
    }
}
