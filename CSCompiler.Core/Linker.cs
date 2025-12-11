using System.Diagnostics;

namespace CSCompiler.Core
{
    public class Linker
    {
        private readonly string linkerBackend = "clang";

        public void LinkObjectFile(string objectFilePath, string outputFilePath)
        {
            //string linkCommand = $"{linkerBackend} {objectFilePath} -o {outputFilePath}";

            // Set up the process to call clang for linking
            Process process = new Process();
            process.StartInfo.FileName = linkerBackend; 
            process.StartInfo.ArgumentList.Add(objectFilePath);
            process.StartInfo.ArgumentList.Add("-o");
            process.StartInfo.ArgumentList.Add(outputFilePath);

            // Execute the process
            process.Start();
            process.WaitForExit();
        }
    }
}
