# House messages

House messages are private, house-scoped notifications. An administrator can send a message from **Admin → House Messages**; system processes can also create messages through `IHouseMessageService`. Every message has a subject, Markdown body, sender name, send time, house, and read/deleted flags.

House leaders see messages only for the house selected in their `HouseLeaderHouseId` session claim. The dashboard shows an unread notification and the three most recent messages. Opening **Messages** lets a leader read messages and explicitly mark them read.

Deletion is soft: deleting a message sets `IsDeleted` and excludes it from all normal reads. It is retained in the database for audit purposes. Markdown is rendered through the existing sanitised renderer, which disables raw HTML.

MCP clients use `list_house_messages`, `create_house_message`, `update_house_message`, `mark_house_message_read`, and `delete_house_message`. Creation, update, and deletion are Administrator-only. Reading and marking a message read requires an administrator or a HouseLeader assigned to that house.
