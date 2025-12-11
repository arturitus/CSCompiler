using CSCompiler.Core;

namespace CSCompiler
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string code = @"
            static class Program
            {
                int num2 = 34;
                static int Test(string pa)
                {
                    //Printf(""pa"");
                    int[] nums = { 1, 2, 3 };
                    for(int i = 0; i<3; i++)
                    {
                        //Printf(""%d\n"", i);
                        Printf(""%d\n"", nums[i]);
                    }
                    //foreach(int numIndex in nums)
                    //{
                    //    Printf(""%d\n"", numIndex);                        
                    //}
                    //Printf(""%d\n"", nums[0]);
                    //Printf(""%d\n"", nums[1]);
                    //Printf(""%d\n"", nums[2]);
                    //Printf(""pt\n"");
                    //if(true)
                    //{
                    //    Printf(""pt\n"");
                    //}
                    //int i = 0;
                    //while(i<10)
                    //{
                    //    Printf(""%d\n"", i);
                    //    i++;     
                    //}
                    //while(1)
                    //{
                    //    Printf(""pt\n"");
                    //    //i = i+1;     
                    //}
                    //Printf(""pt\n"");

                    //else if(false)
                    //{
                    //    Printf(""pf"");
                    //} 
                    //else
                    //{
                    //    Printf(""pe"");
                    //}
                    return;
                }
                static void Main(string[] args)
                {
                    int num = 5;
                    string he = ""Helloo, world!"";
                    //PrintLine(num);
                    // printLn(""Helloo, world!"");
                    num = 4;
                    //print(num);
                    //PrintLine(4);
                    Printf(""%d\n"", num);
                    Printf(""Helloo, world!\n"");
                    Test();
                    //PrintLine(he);
                    return;
                }            
            }
        ";
            //new CsCompiler(code);
            Compiler c = new Compiler("output", code);
            c.Compile();
        }
    }
}
