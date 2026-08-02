using Microsoft.CodeAnalysis;
using SolutionAnalyzer.Interfaces;
using SolutionAnalyzer.Services.Strategies;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Services
{
    public class AnalysisStrategyFactory : IAnalysisStrategyFactory
    {
        private readonly IServiceProvider _serviceProvider;

        public AnalysisStrategyFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public IAnalysisStrategy CreateStrategy(IMethodSymbol method)
        {
            if (method.IsAbstract || method.IsVirtual || method.ContainingType.TypeKind == TypeKind.Interface)
            {
                return (IAnalysisStrategy)_serviceProvider.GetService(typeof(AbstractMethodAnalysisStrategy));
            }

            return (IAnalysisStrategy)_serviceProvider.GetService(typeof(ConcreteMethodAnalysisStrategy));
        }
    }
}
