using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class AnalysisMetrics
    {
        public int MethodsProcessed { get; set; }
        public int MethodsSkipped { get; set; }
        public TimeSpan ProcessingTime { get; set; }
        public int MaxDepthReached { get; set; }
    }
}
