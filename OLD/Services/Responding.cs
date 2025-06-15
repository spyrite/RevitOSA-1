using Autodesk.Revit.DB;
using RevitOSA.AppServices;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RevitOSA.CoreResponding
{
    public enum NotificationName
    {
        RCChangingHost,
        NewPaperSizeAdded,
        DuplicateATDeleted,
        UnableToSendToSTDFileDueMark,
        UnableToSendToSTDFileDueZone,
        SendedToSTDFileOverlappingExistAndDeleted,
        UnableToDrawAreaReinforcementBorders,
        UnableToDesignRebarNotification
    }

    internal class Notification
    {
        protected static Guid GUID;
        public FailureDefinitionId DefinitionId;
        protected string MessageText;
        protected FailureDefinition Definition;
        public NotificationName Name;
    }
    internal class RCChangingHostNotification : Notification
    {
        internal RCChangingHostNotification()
        {
            GUID = new Guid("E6ADD98C-6F68-4B44-A46E-78EB5A2F0649");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Для арматурного контейнера назначен новый хост взамен старого хоста.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.RCChangingHost;
        }
    }
    internal class NewPapersizeAddedNotification : Notification
    {
        internal NewPapersizeAddedNotification()
        {
            GUID = new Guid("04672D42-9B89-42A5-8C86-0A16D2F292A7");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "В конфигурацию текущего принтера был добавлен новый размер бумаги.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.NewPaperSizeAdded;
        }
    }
    internal class DuplicateATDetectedNotification : Notification
    {
        internal DuplicateATDetectedNotification()
        {
            GUID = new Guid("2079C24E-CC67-4A75-8743-B54B444CA0C9");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Некоторые сборки были удалены. Названия типов совпадают с существующими.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.DuplicateATDeleted;
        }
    }
    internal class UnableToSendToSTDFileDueMarkNotification : Notification
    {
        internal UnableToSendToSTDFileDueMarkNotification()
        {
            GUID = new Guid("FF56E3EE-A61E-4839-9FD4-226EB6BA50C6");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен параметр 'Марка'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToSendToSTDFileDueMark;
        }
    }
    internal class UnableToSendToSTDFileDueZoneNotification : Notification
    {
        internal UnableToSendToSTDFileDueZoneNotification()
        {
            GUID = new Guid("BDD90162-B0F0-4B51-8F74-04956ECFC7CE");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен или отсутствует параметр '1П_Зона'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToSendToSTDFileDueZone;
        }
    }
    internal class SendedToSTDFileOverlappingExistAndDeletedNotification : Notification
    {
        internal SendedToSTDFileOverlappingExistAndDeletedNotification()
        {
            GUID = new Guid("614901B2-C91A-4F66-BE57-7CCBD635700D");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Некоторые cборки были удалены. Накладываются на существующие.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.SendedToSTDFileOverlappingExistAndDeleted;
        }
    }
    internal class UnableToDrawAreaReinforcementBordersNotification: Notification
    {
        internal UnableToDrawAreaReinforcementBordersNotification()
        {
            GUID = new Guid("8A82B0D9-6A2A-413C-8E3D-E2857E3E8C2C");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не будут прорисованы границы зон раскладки арматурных стержей. Не задан тип в 'Настройках параметров аннотаций'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToDrawAreaReinforcementBorders;
        }
    }
    internal class UnableToDesignRebarNotification : Notification
    {
        internal UnableToDesignRebarNotification()
        {
            GUID = new Guid("1152446D-BA30-4656-B342-ADC107EE2C27");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Невозможно переопределить графику арматуры. Не определен 'главный элемент' текущего вида.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToDesignRebarNotification;
        }
    }

    internal static class Responder
    {
        internal static void RaiseNotification(Document doc, NotificationName notificationName,
            List<ElementId> failingElemIds1, List<ElementId> failingElemIds2)
        {
            FailureMessage fm = new FailureMessage(Application.UserNotificationIds[notificationName]);
            if (failingElemIds1 != null && failingElemIds1.Count > 0)
            {
                if (failingElemIds1.Count == 1) fm.SetFailingElement(failingElemIds1.First());
                else fm.SetFailingElements(failingElemIds1);

                if (failingElemIds2 != null && failingElemIds2.Count > 0)
                {
                    if (failingElemIds2.Count == 1) fm.SetAdditionalElement(failingElemIds2.First());
                    else fm.SetFailingElements(failingElemIds2);
                }
            }
            doc.PostFailure(fm);
        }
    }

}
