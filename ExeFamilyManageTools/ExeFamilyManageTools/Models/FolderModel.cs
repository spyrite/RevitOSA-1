using Autodesk.Revit.DB;
using FilterTreeControlWPF;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace RevitOSA.ExeFamilyManageTools.Models
{
    public class FolderModel
    {
        public DirectoryInfo Info { get; set; }

        public FolderModel(DirectoryInfo dir)
        {
            Info = dir;
        }

        public FolderModel(string path)
        {
            Info = new DirectoryInfo(path);
        }

        public string Caption
        {
            get { return Info.Name; }
        }
        public IList Children
        {
            get
            {
                
                var subDirItems = new List<FolderModel>();

                foreach (var dir in Info.GetDirectories())
                    subDirItems.Add(new FolderModel(dir));

                return new CompositeCollection()
            {
                new CollectionContainer { Collection = subDirItems },
                new CollectionContainer { Collection = Info.GetFiles() }
            };
            }
        }
    }

    public class UserDirectory
    {
        public ObservableCollection<UserFile> Files { get; set; } = new ObservableCollection<UserFile>();
        public ObservableCollection<UserDirectory> Subfolders { get; set; } = new ObservableCollection<UserDirectory>();

        //  Concat demands a non-null argument
        public IEnumerable Items { get { return Subfolders?.Cast<Object>().Concat(Files); } }

        public String DirectoryPath { get; set; }
        public String Name { get { return System.IO.Path.GetFileName(DirectoryPath); } }
    }

    public class UserFile
    {
        public String FilePath { get; set; }
        public Category Category { get; set; }

        public String Name { get { return System.IO.Path.GetFileName(FilePath); } }
    }

}
