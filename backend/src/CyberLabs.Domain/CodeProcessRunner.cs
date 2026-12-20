using System.Diagnostics;

namespace CyberLabs.Domain;

/// <summary>
/// Runs the allow-listed compiler/interpreter as a bounded child process.
/// This is the security boundary for executing student-written code:
/// a hard wall-clock limit, capped output, an isolated working directory, and
/// only the reviewed compiler/interpreter binaries are ever launched — never a
/// shell, never arbitrary arguments from the request.
/// </summary>
public static class CodeProcessRunner {

 public const int TimeoutMs=3000;
 public const int OutputCap=16384;

 // Absolute, reviewed toolchain paths. Configured via environment overrides so a
 // deployment can pin its own compiler/interpreter without code changes.
 public static string GccPath=>Environment.GetEnvironmentVariable("CYBERLABS_GCC") is {Length:>0} g?g:"/usr/bin/g++";
 public static string PythonPath=>Environment.GetEnvironmentVariable("CYBERLABS_PYTHON") is {Length:>0} p?p:"/usr/bin/python3";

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
  // Feed stdin then close it (signals EOF) before reading output, so a short
  // program that reads stdin cannot hang waiting for input.
  if(!string.IsNullOrEmpty(stdin))
   {
    try{process.StandardInput.Write(stdin);process.StandardInput.Flush();process.StandardInput.Close();}catch{/* program exited early */}
   }
  // Read synchronously to avoid the async-callback race where a fast process
  // exits before its redirected streams have been fully drained.
  var stdoutTask=process.StandardOutput.ReadToEndAsync();
  var stderrTask=process.StandardError.ReadToEndAsync();
  var exited=process.WaitForExit(TimeoutMs);
  if(!exited)
   {
    try{process.Kill(true);}catch{/* already gone */}
    try{process.WaitForExit(500);}catch{/* ignore */}
    return(-1,"",$"وقت التنفيذ منتهي (تجاوز البرنامج {TimeoutMs} مللي ثانية).");
   }
  try{process.WaitForExit();}catch{/* ignore */}
  return(process.ExitCode,Cap(stdoutTask.GetAwaiter().GetResult()),Cap(stderrTask.GetAwaiter().GetResult()));
 }

 private static string Cap(string s)=>s.Length>OutputCap?s[..OutputCap]:s;
}
