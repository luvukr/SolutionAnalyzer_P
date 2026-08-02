using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Interfaces
{
    // Cache interface for processed methods
    public interface IAnalysisCache
    {
        bool IsProcessed(string signature);
        void MarkAsProcessed(string signature);
        void Clear();
    }
}
