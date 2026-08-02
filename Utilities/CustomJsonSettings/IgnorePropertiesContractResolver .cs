using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace SolutionAnalyzer.Utilities.CustomJsonSettings
{
    public class IgnorePropertiesContractResolver : DefaultContractResolver
    {
        private readonly HashSet<string> _ignoredProperties;

        public IgnorePropertiesContractResolver(IEnumerable<string> ignoredProperties)
        {
            _ignoredProperties = new HashSet<string>(ignoredProperties);
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            JsonProperty property = base.CreateProperty(member, memberSerialization);

            if (_ignoredProperties.Contains(property.PropertyName))
            {
                property.ShouldSerialize =
                    instance =>
                    {
                        return false; // Don't serialize this property
                    };
            }

            return property;
        }
    }
}
