using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.LLM.Interfaces
{
    public interface ILLMClientFactory
    {
        ILLMClient CreateClient(string clientType, string apiKey);
    }
}
