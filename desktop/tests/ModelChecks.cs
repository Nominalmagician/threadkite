using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
namespace ThreadKite
{
    internal static partial class Checks
    {
        static partial void Full(string[] args,string home)
        {
            if(args.Contains("live")) {
                var guide=new Storage(Storage.DefaultFolder).Catalog();
                var source=new Codex(home,guide);
                var watch=Stopwatch.StartNew();
                var data=source.Read(J.Now,true);
                Console.WriteLine("sessions={0}, projects={1}, pending={2}, hints={3}, {4} ms, {5} curated",data.Count,data.Select(s=>s.Group).Distinct().Count(),data.Count(s=>s.Pending.Any(p=>!p.Soft)),data.Count(s=>s.Pending.Any(p=>p.Soft)),watch.ElapsedMilliseconds,data.Count(s=>s.Check!=""));
                Console.WriteLine("Status groups "+String.Join(" ",data.GroupBy(x=>x.Status).Select(g=>g.Key+"="+g.Count())));
                watch.Restart();
                var cached=source.Read(J.Now,false);
                Console.WriteLine("cached={0} ms, catalog={1}, detail={2}, messages={3}, files={4}",watch.ElapsedMilliseconds,guide!=null,data.Count(s=>s.Goal!=""),data.Sum(s=>s.Log.Count),data.Sum(s=>s.Files.Count));
                Assert(data.Count==cached.Count,"Cache");
                Assert(data.Count(s=>s.Log.Count>0)>0,"Content");
            }
            RunTests(args);
        }
        static partial void RunTests(string[] args);
    }
}
