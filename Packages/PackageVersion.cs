//==============================================================================  
/// MIT License  
///  
/// Copyright (c) 2023 Rockwell Automation, Inc.  
///  
/// Permission is hereby granted, free of charge, to any person obtaining a copy  
/// of this software and associated documentation files (the "Software"), to deal  
/// in the Software without restriction, including without limitation the rights  
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell  
/// copies of the Software, and to permit persons to whom the Software is  
/// furnished to do so, subject to the following conditions:  
///  
/// The above copyright notice and this permission notice shall be included in all  
/// copies or substantial portions of the Software.  
///  
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR  
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,  
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE  
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER  
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,  
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE  
/// SOFTWARE.  
///  
//==============================================================================

using System.ComponentModel;
using System.Text.Json.Serialization;

namespace PackageFeedServer.Packages {

    public class PackageVersion {
        /// <summary>
        /// See <see cref="PackageVersion.Name"/>
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Description"/>
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Documentation"/>
        /// </summary>
        public string Documentation { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.ReleaseNotes"/>
        /// </summary>
        public string ReleaseNotes { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Author"/>
        /// </summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Owner"/>
        /// </summary>
        public string Owner { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Created"/>
        /// </summary>
        public DateTime Created { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// See <see cref="PackageVersion.Tags"/>
        /// </summary>
        public string Tags { get; set; } = string.Empty;

        public Version Version { get; set; } = new Version();

        /// <summary>
        /// See <see cref="PackageVersion.Dependencies"/>
        /// </summary>
        public IEnumerable<DependencyVersion> Dependencies { get; set; } = [];

        /// <summary>
        /// See <see cref="PackageVersion.Type"/>
        /// </summary>
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PackageType Type { get; set; } = PackageType.Catalog;

        /// <summary>
        /// See <see cref="PackageVersion.RequiredVersion"/>
        /// </summary>
        public string RequiredVersion { get; set; } = "";

        /// <summary>
        /// See <see cref="PackageVersion.RequiredEdition"/>
        /// </summary>
        public string RequiredEdition { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.RequiredLicense"/>
        /// </summary>
        public string RequiredLicense { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Icon"/>
        /// </summary>
        public string Icon { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.ExtraData"/>
        /// </summary>
        public Dictionary<string, string>? ExtraData { get; set; } = null;

        ///// <summary>
        ///// See <see cref="PackageVersion.AdoptableTypes"/>
        ///// </summary>
        //public IEnumerable<TypeAdoptionPattern> AdoptableTypes { get; set; }

        /// <summary>
        /// See <see cref="PackageVersion.Install"/>
        /// </summary>
        public string Install { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Uninstall"/>
        /// </summary>
        public string Uninstall { get; set; } = string.Empty;

        /// <summary>
        /// See <see cref="PackageVersion.Properties"/>
        /// </summary>
        public Dictionary<string, object>? Properties { get; set; }
    }
    
    /// <summary>
    /// Represents a dependency with a name and version.
    /// </summary>
    public class DependencyVersion {
        /// <summary>
        /// The name of the dependency package.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The version of the dependency package.
        /// </summary>
        public string Version { get; set; } = string.Empty;
    }
    

    /// <summary>
    /// The possible types for a package. Each package target will support a subset of these types.
    /// </summary>
    [Description("The type of package.")]
    public enum PackageType {
        /// <summary>
        /// <see cref="ScriptContainer"/> payload. A model script. 
        /// </summary>
        Script,

        /// <summary>
        /// <see cref="Visuals.Catalog"/> payload.
        /// </summary>
        Catalog,

        /// <summary>
        /// <see cref="ScriptContainer"/> payload. Installed as a plugin.
        /// </summary>
        Plugin,

        /// <summary>
        /// <see cref="Visual"/> payload stored in a .demo3d file. May reference scripts and other resources.
        /// </summary>
        Component,

        /// <summary>
        /// Raw3D payload.
        /// </summary>
        CAD,

        /// <summary>
        /// Custom payload.
        /// </summary>
        Custom
    }
}
