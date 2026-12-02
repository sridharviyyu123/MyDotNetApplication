using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceProcess;
using System.Text;

namespace SMS1962
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        static void Main()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new SMSService()
            };
            ServiceBase.Run(ServicesToRun);
        }

        //        static void Main()
        //        {
        //#if DEBUG           //use this to debug without service installation
        //            SMSService service = new SMSService();
        //            service.OnDebug();
        //#else
        //                    ServiceBase[] ServicesToRun;
        //                    ServicesToRun = new ServiceBase[]
        //                    {
        //                        new wsSingleShift()
        //                    };
        //                    ServiceBase.Run(ServicesToRun);
        //#endif


        //        }
    }
}
