using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using SolutionAnalyzer.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Models
{
    public class Node
    {
        public Node(int level, Node parent, IMethodSymbol methodSymbol, ArgumentListSyntax passedArgumentList = null)
        {
            Level = level;
            Parent = parent;
            MethodSymbol = methodSymbol;
            //PassedArgumentList = passedArgumentList;
            if (MethodInfo != null)
                MapArgumentsToParameters(MethodInfo, passedArgumentList);
        }
        public int CalledOrder { get; private set; }

        public int Level { get; private set; }

        public Node Parent { get; private set; }

        //public ArgumentListSyntax PassedArgumentList { get; private set; }
        public string LLMGeneratedSummary { get; private set; }
        public string TechnicalIssues { get; private set; }

        private IMethodSymbol _methodSymbol;

        public IMethodSymbol MethodSymbol
        {
            get => _methodSymbol;
            private set
            {
                _methodSymbol = value;
                MethodInfo = _methodSymbol?.GetMethodInfo(); // Auto-update MethodInfo
            }
        }

        public MethodInfoLight MethodInfo { get; private set; }

        public List<Node> Children { get; private set; } = [];

        public List<Node> Siblings { get; private set; } = [];


        public bool IsSkipped { get; private set; } = false;


        public void SetSummary(string _llmGeneratedSummary)
        {
            LLMGeneratedSummary = _llmGeneratedSummary.Replace("\n", Environment.NewLine);

        }
        public void SetTechnicalIssues(string _llmGeneratedIssues)
        {
            TechnicalIssues = _llmGeneratedIssues.Replace("\n", Environment.NewLine);

        }
        public void SetCalledOrder(int i)
        {
            CalledOrder = i;

        }

        public void SkipAnalysis(bool isToBeSkipped)
        {
            IsSkipped = isToBeSkipped;

        }

        public Node AddChild(IMethodSymbol child, ArgumentListSyntax passedArgumentList = null)
        {
            var node = new Node(Level + 1, this, child, passedArgumentList);
            Children.Add(node);
            return node;
        }
        public Node AddSibling(IMethodSymbol sibling, ArgumentListSyntax passedArgumentList = null)
        {
            var node = new Node(Level, this.Parent, sibling, passedArgumentList);
            Siblings.Add(node);
            return node;

        }

        public async Task TraverseAsync(Action<Node> action)
        {
            action(this); // Process the current node

            // Traverse each child
            foreach (var child in Children.Where(x => !x.IsSkipped))
            {
                await child.TraverseAsync(action);
            }

            // If there are siblings, traverse them in parallel
            List<Task> siblingTasks = new List<Task>();
            foreach (var sibling in Siblings)
            {
                siblingTasks.Add(Task.Run(() => sibling.TraverseAsync(action)));
            }

            await Task.WhenAll(siblingTasks); // Wait for all sibling traversals to finish
        }



        public async Task TraverseAsync()
        {

            // Traverse each child
            foreach (var child in Children.Where(x => !x.IsSkipped))
            {
                await child.TraverseAsync();
            }



            //// If there are siblings, traverse them in parallel
            //List<Task> siblingTasks = new List<Task>();
            //foreach (var sibling in Siblings)
            //{
            //    siblingTasks.Add(Task.Run(() => sibling.TraverseAsync(action)));
            //}

            //await Task.WhenAll(siblingTasks); // Wait for all sibling traversals to finish
        }

        // Deep copy method
        public Node DeepCopy()
        {
            // Create a new instance of Node
            Node clonedNode = new Node(this.Level, this.Parent, this.MethodSymbol, null); // Pass null for ArgumentListSyntax as it's commented out

            // Copy value type properties
            clonedNode.CalledOrder = this.CalledOrder;
            clonedNode.IsSkipped = this.IsSkipped;
            clonedNode.LLMGeneratedSummary = this.LLMGeneratedSummary;
            clonedNode.TechnicalIssues = this.TechnicalIssues;
            // Deep copy reference type properties
            // MethodSymbol and MethodInfo are likely immutable or represent metadata, 
            // so we can probably copy the references for them. However, if they 
            // were mutable, you'd need to deep copy them as well.
            clonedNode.MethodSymbol = this.MethodSymbol;
            clonedNode.MethodInfo = this.MethodInfo;

            // Deep copy lists
            clonedNode.Children = [];
            foreach (var child in this.Children)
            {
                clonedNode.Children.Add(child.DeepCopy()); // Recursively deep copy children
            }

            clonedNode.Siblings = [];
            foreach (var sibling in this.Siblings)
            {
                clonedNode.Siblings.Add(sibling.DeepCopy()); // Recursively deep copy siblings
            }

            return clonedNode;
        }


        private static void MapArgumentsToParameters(MethodInfoLight _methodInfoLight, ArgumentListSyntax passedArgumentList)
        {
            if (passedArgumentList == null) return;
            // Map arguments to parameters
            var positionalIndex = 0;


            foreach (var argumentSyntax in passedArgumentList.Arguments)
            {
                // If named argument, match by name
                if (argumentSyntax.NameColon != null)
                {
                    var paramName = argumentSyntax.NameColon.Name.Identifier.Text;
                    var matchingParam = _methodInfoLight.Parameters.FirstOrDefault(p => p.Name == paramName);
                    if (matchingParam != null)
                    {
                        matchingParam.PassedArgument = argumentSyntax.ToFullString();
                    }
                }
                else
                {
                    // Positional
                    if (positionalIndex < _methodInfoLight.Parameters.Count)
                    {
                        var paramSymbol = _methodInfoLight.Parameters[positionalIndex];
                        paramSymbol.PassedArgument = argumentSyntax?.ToFullString();
                        positionalIndex++;
                    }
                }
            }

        }

    }



}
