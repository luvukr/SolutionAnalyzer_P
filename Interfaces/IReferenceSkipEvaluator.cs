using SolutionAnalyzer.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    public interface IReferenceSkipEvaluator
    {
        bool ShouldSkip(DetailedReferenceLocation reference);
    }
}
