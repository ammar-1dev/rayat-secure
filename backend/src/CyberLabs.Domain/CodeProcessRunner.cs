using System.Diagnostics;
using System.Text;

namespace CyberLabs.Domain;

/// <summary>
/// Runs the allow-listed compiler/interpreter as a bounded child process.
/// Security boundary: hard wall-clock limit, streaming output cap (prevents unbounded
/// memory buffering), always-closed stdin (signals EOF even when stdin is empty),
/// an isolated working directory, and strictly allow-listed binaries — never a shell.
/// </summary>
public static class CodeProcessRunner {

 public const int TimeoutMs=3000;
 public const int OutputCap=16384;

 // Absolute or PATH-resolved reviewed toolchain paths. Overridable via environment variables.
 public static string GccPath=>Environment.GetEnvironmentVariable("CYBERLABS_GCC") is {Length:>0} g
  ? g
  : OperatingSystem.IsWindows()?"g++":"/usr/bin/g++";

 public static string PythonPath=>Environment.GetEnvironmentVariable("CYBERLABS_PYTHON") is {Length:>0} p
  ? p
  : OperatingSystem.IsWindows()?"python":"/usr/bin/python3";

 public static (int code,string stdout,string stderr) Run(string fileName,string arguments,string workingDirectory,string stdin)
 {
  var psi=new ProcessStartInfo
  {
   FileName=fileName,
   Arguments=arguments,
   RedirectStandardInput=true,
   RedirectStandardOutput=true,
   RedirectStandardError=true,
   UseShellExecute=false,
   WorkingDirectory=workingDirectory,
   CreateNoWindow=true
  };
  using var process=Process.Start(psi)!;
  // Always feed (when present) and close stdin so programs reading stdin never hang until TimeoutMs.
  try
  {
   if(!string.IsNullOrEmpty(stdin))
   {
    process.StandardInput.Write(stdin);
    process.StandardInput.Flush();
   }
  }
  catch{/* program exited before reading stdin */}
  finally
  {
   try{process.StandardInput.Close();}catch{/* already closed/exited */}
  }

  // Drain stdout/stderr concurrently with a strict memory cap so runaway output cannot exhaust RAM.
  var stdoutTask=ReadCappedAsync(process.StandardOutput,OutputCap);
  var stderrTask=ReadCappedAsync(process.StandardError,OutputCap);
  var exited=process.WaitForExit(TimeoutMs);
  if(!exited)
  {
   try{process.Kill(true);}catch{/* already gone */}
   try{process.WaitForExit(500);}catch{/* ignore */}
   return(-1,"",$"وقت التنفيذ منتهي (تجاوز البرنامج {TimeoutMs} مللي ثانية).");
  }
  try{process.WaitForExit();}catch{/* ignore */}
  return(process.ExitCode,SafeResult(stdoutTask),SafeResult(stderrTask));
 }

 private static async Task<string> ReadCappedAsync(StreamReader reader,int cap)
 {
  var buffer=new char[1024];
  var sb=new StringBuilder(Math.Min(cap,4096));
  int read;
  while((read=await reader.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false))>0)
  {
   var remaining=cap-sb.Length;
   if(remaining>0)sb.Append(buffer,0,Math.Min(read,remaining));
   // Continue draining after reaching cap so child process does not deadlock on a full pipe.
  }
  return sb.ToString();
 }

 private static string SafeResult(Task<string> task)
 {
  try{return task.Wait(500)?task.Result:"";}
  catch{return "";}
 }
}
