using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace UnityEngine
{
    public static class Debug { public static void Log(object o) {} public static void LogError(object o) {} public static void LogWarning(object o) {} }
    public static class JsonUtility
    {
        public static T FromJson<T>(string text) => JsonSerializer.Deserialize<T>(text,new JsonSerializerOptions {IncludeFields=true});
    }
}
public static class RunDataCapture { public static object Current => null; }
public partial class ServoCycleUnderTest
{
    public const int ContactApiVersion=6;
    public const string ContactProfile="contact-recovery-v4-20261105";
    private AssemblyConfirmation assemblyConfirmation;
    public bool PromptCleared => assemblyConfirmation==null;
    public int Stops, Evidence;
    public Func<int,Task<CommandResult>> Status;
    private int polls;
    public Task<CommandResult> Run(double timeout,CancellationToken cancel=default) => RunMeasuredCycleAsync("auto_cycle","OK",true,cancel,timeout);
    private Task<CommandResult> QueryStatusAsync() => Status(polls++);
    private Task<CommandResult> SendPublicCommandAsync(string command,bool unlock) => Task.FromResult(Reply());
    private Task<CommandResult> StopToolAsync() { Stops++; return Task.FromResult(Reply()); }
    private Task CaptureContactEvidenceAsync(int id,object session) { Evidence++; return Task.CompletedTask; }
    private CommandResult Failure(string error) => new(false,"",error);
    public static CommandResult Reply(bool active=true,bool waiting=false,int id=1,string firstError="") => new(true,JsonSerializer.Serialize(new {
        ok=true,contact_api_version=6,contact_profile=ContactProfile,exit_optimization_supported=true,
        tool_stop_confirmation_supported=true,contact_session_supported=true,assembly_workflow_supported=true,
        cycle_id=id,configuration_id="frozen",cycle_active=active,cycle_phase=active?"WAIT_SEATED":"DONE",
        cycle_result=active?"":"OK",cycle_error="",cycle_first_error=firstError,
        cycle_confirmation_json=waiting?"{\"cycle_id\":1,\"event\":\"seated\",\"confirmation_id\":\"test\",\"text\":\"confirm\"}":""
    }),"");
}
class Program
{
    static int count;
    static void Check(bool value,string reason) { if(!value)throw new Exception(reason);count++;Console.WriteLine("PASS "+reason); }
    static async Task Main()
    {
        var controller=new ServoCycleUnderTest(); var watch=Stopwatch.StartNew();
        controller.Status=async i=> {if(i>0)await Task.Delay(350);return ServoCycleUnderTest.Reply(active:i<3,waiting:i==1 || i==2);};
        var reply=await controller.Run(.2);
        Check(reply.Success && watch.Elapsed.TotalSeconds>.8,"production C# excludes human waiting from a shorter action budget");
        Check(controller.Stops==0 && controller.PromptCleared && controller.Evidence==1,"successful continuation clears prompt and captures evidence without stopping");
        controller=new ServoCycleUnderTest();controller.Status=async i=>{if(i>0)await Task.Delay(350);return ServoCycleUnderTest.Reply();};
        reply=await controller.Run(.2);Check(!reply.Success && controller.Stops==1,"active execution still times out and stops");
        using(var cancel=new CancellationTokenSource())
        {
            controller=new ServoCycleUnderTest();controller.Status=i=>{if(i==1)cancel.Cancel();return Task.FromResult(ServoCycleUnderTest.Reply(waiting:i>0));};
            reply=await controller.Run(10,cancel.Token);Check(!reply.Success && controller.Stops==1 && controller.PromptCleared,"cancel during human waiting still stops and revokes prompt");
        }
        controller=new ServoCycleUnderTest();controller.Status=i=>Task.FromResult(ServoCycleUnderTest.Reply(id:i>0?2:1));
        reply=await controller.Run(10);Check(!reply.Success && controller.Stops==1,"another cycle result cannot complete the current action");
        controller=new ServoCycleUnderTest();controller.Status=i=>Task.FromResult(ServoCycleUnderTest.Reply(firstError:i>0?"actual stop unconfirmed":""));
        reply=await controller.Run(10);Check(!reply.Success && reply.Error=="actual stop unconfirmed" && controller.Stops==1,"first failure survives cleanup");
        Console.WriteLine("SERVO_CYCLE_TESTS_PASS "+count);
    }
}
