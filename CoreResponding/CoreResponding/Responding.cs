using Autodesk.Revit.DB;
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
        UnableToDrawAreaReinforcementBorders
    }

    public class Notification
    {
        protected static Guid GUID;
        public FailureDefinitionId DefinitionId;
        protected string MessageText;
        protected FailureDefinition Definition;
        public NotificationName Name;
    }
    public class RCChangingHostNotification : Notification
    {
        public RCChangingHostNotification()
        {
            GUID = new Guid("E6ADD98C-6F68-4B44-A46E-78EB5A2F0649");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Для арматурного контейнера назначен новый хост взамен старого хоста.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.RCChangingHost;
        }
    }
    public class NewPapersizeAddedNotification : Notification
    {
        public NewPapersizeAddedNotification()
        {
            GUID = new Guid("04672D42-9B89-42A5-8C86-0A16D2F292A7");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "В конфигурацию текущего принтера был добавлен новый размер бумаги.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.NewPaperSizeAdded;
        }
    }
    public class DuplicateATDetectedNotification : Notification
    {
        public DuplicateATDetectedNotification()
        {
            GUID = new Guid("2079C24E-CC67-4A75-8743-B54B444CA0C9");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Некоторые сборки были удалены. Названия типов совпадают с существующими.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.DuplicateATDeleted;
        }
    }
    public class UnableToSendToSTDFileDueMarkNotification : Notification
    {
        public UnableToSendToSTDFileDueMarkNotification()
        {
            GUID = new Guid("FF56E3EE-A61E-4839-9FD4-226EB6BA50C6");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен параметр 'Марка'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToSendToSTDFileDueMark;
        }
    }
    public class UnableToSendToSTDFileDueZoneNotification : Notification
    {
        public UnableToSendToSTDFileDueZoneNotification()
        {
            GUID = new Guid("BDD90162-B0F0-4B51-8F74-04956ECFC7CE");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не удалось отправить в файл КЖИ перечисленные элементы. Не заполнен или отсутствует параметр '1П_Зона'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToSendToSTDFileDueZone;
        }
    }
    public class SendedToSTDFileOverlappingExistAndDeletedNotification : Notification
    {
        public SendedToSTDFileOverlappingExistAndDeletedNotification()
        {
            GUID = new Guid("614901B2-C91A-4F66-BE57-7CCBD635700D");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Некоторые cборки были удалены. Накладываются на существующие.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.SendedToSTDFileOverlappingExistAndDeleted;
        }
    }
    public class UnableToDrawAreaReinforcementBordersNotification: Notification
    {
        public UnableToDrawAreaReinforcementBordersNotification()
        {
            GUID = new Guid("8A82B0D9-6A2A-413C-8E3D-E2857E3E8C2C");
            DefinitionId = new FailureDefinitionId(GUID);
            MessageText = "Не будут прорисованы границы зон раскладки арматурных стержей. Не задан тип в 'Настройках параметров аннотаций'.";
            Definition = FailureDefinition.CreateFailureDefinition(DefinitionId, FailureSeverity.Warning, MessageText);
            Name = NotificationName.UnableToDrawAreaReinforcementBorders;
        }
    }



}
