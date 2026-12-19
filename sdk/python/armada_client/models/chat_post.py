from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_post_state_enum import ChatPostStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.chat_card import ChatCard
    from ..models.chat_mention import ChatMention


T = TypeVar("T", bound="ChatPost")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ConnectionId",
    "ChannelId",
    "Text",
    "Mentions",
    "CardVersion",
    "CardOpen",
    "State",
    "Attempts",
    "NextAttemptUtc",
    "CreatedUtc",
    "LinkId",
    "ThreadId",
    "SourceKey",
    "ThreadPostId",
    "MessageThreadId",
    "ItemId",
    "Card",
    "UpdateDueUtc",
    "EmployeeId",
    "AuthorName",
    "LineageId",
    "ConversationId",
    "ProviderMessageId",
    "ErrorCode",
    "Error",
    "SentUtc",
)


@_attrs_define
class ChatPost:
    """
    Attributes:
        id (str):
        tenant_id (str):
        connection_id (str):
        channel_id (str):
        text (str):
        mentions (list[ChatMention]):
        card_version (int):
        card_open (bool):
        state (ChatPostStateEnum):
        attempts (int):
        next_attempt_utc (datetime.datetime):
        created_utc (datetime.datetime):
        link_id (None | str | Unset):
        thread_id (None | str | Unset):
        source_key (None | str | Unset):
        thread_post_id (None | str | Unset):
        message_thread_id (None | str | Unset):
        item_id (None | str | Unset):
        card (ChatCard | None | Unset):
        update_due_utc (datetime.datetime | None | Unset):
        employee_id (None | str | Unset):
        author_name (None | str | Unset):
        lineage_id (None | str | Unset):
        conversation_id (None | str | Unset):
        provider_message_id (None | str | Unset):
        error_code (None | str | Unset):
        error (None | str | Unset):
        sent_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    connection_id: str
    channel_id: str
    text: str
    mentions: list[ChatMention]
    card_version: int
    card_open: bool
    state: ChatPostStateEnum
    attempts: int
    next_attempt_utc: datetime.datetime
    created_utc: datetime.datetime
    link_id: None | str | Unset = UNSET
    thread_id: None | str | Unset = UNSET
    source_key: None | str | Unset = UNSET
    thread_post_id: None | str | Unset = UNSET
    message_thread_id: None | str | Unset = UNSET
    item_id: None | str | Unset = UNSET
    card: ChatCard | None | Unset = UNSET
    update_due_utc: datetime.datetime | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    author_name: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    provider_message_id: None | str | Unset = UNSET
    error_code: None | str | Unset = UNSET
    error: None | str | Unset = UNSET
    sent_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.chat_card import ChatCard  # noqa: PLC0415

        id = self.id

        tenant_id = self.tenant_id

        connection_id = self.connection_id

        channel_id = self.channel_id

        text = self.text

        mentions = []
        for mentions_item_data in self.mentions:
            mentions_item = mentions_item_data.to_dict()
            mentions.append(mentions_item)

        card_version = self.card_version

        card_open = self.card_open

        state = self.state.value

        attempts = self.attempts

        next_attempt_utc = utc_text(self.next_attempt_utc)

        created_utc = utc_text(self.created_utc)

        link_id: None | str | Unset
        if isinstance(self.link_id, Unset):
            link_id = UNSET
        else:
            link_id = self.link_id

        thread_id: None | str | Unset
        if isinstance(self.thread_id, Unset):
            thread_id = UNSET
        else:
            thread_id = self.thread_id

        source_key: None | str | Unset
        if isinstance(self.source_key, Unset):
            source_key = UNSET
        else:
            source_key = self.source_key

        thread_post_id: None | str | Unset
        if isinstance(self.thread_post_id, Unset):
            thread_post_id = UNSET
        else:
            thread_post_id = self.thread_post_id

        message_thread_id: None | str | Unset
        if isinstance(self.message_thread_id, Unset):
            message_thread_id = UNSET
        else:
            message_thread_id = self.message_thread_id

        item_id: None | str | Unset
        if isinstance(self.item_id, Unset):
            item_id = UNSET
        else:
            item_id = self.item_id

        card: dict[str, Any] | None | Unset
        if isinstance(self.card, Unset):
            card = UNSET
        elif isinstance(self.card, ChatCard):
            card = self.card.to_dict()
        else:
            card = self.card

        update_due_utc: None | str | Unset
        if isinstance(self.update_due_utc, Unset):
            update_due_utc = UNSET
        elif isinstance(self.update_due_utc, datetime.datetime):
            update_due_utc = utc_text(self.update_due_utc)
        else:
            update_due_utc = self.update_due_utc

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        author_name: None | str | Unset
        if isinstance(self.author_name, Unset):
            author_name = UNSET
        else:
            author_name = self.author_name

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        provider_message_id: None | str | Unset
        if isinstance(self.provider_message_id, Unset):
            provider_message_id = UNSET
        else:
            provider_message_id = self.provider_message_id

        error_code: None | str | Unset
        if isinstance(self.error_code, Unset):
            error_code = UNSET
        else:
            error_code = self.error_code

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        sent_utc: None | str | Unset
        if isinstance(self.sent_utc, Unset):
            sent_utc = UNSET
        elif isinstance(self.sent_utc, datetime.datetime):
            sent_utc = utc_text(self.sent_utc)
        else:
            sent_utc = self.sent_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "ConnectionId": connection_id,
                "ChannelId": channel_id,
                "Text": text,
                "Mentions": mentions,
                "CardVersion": card_version,
                "CardOpen": card_open,
                "State": state,
                "Attempts": attempts,
                "NextAttemptUtc": next_attempt_utc,
                "CreatedUtc": created_utc,
            }
        )
        if link_id is not UNSET:
            field_dict["LinkId"] = link_id
        if thread_id is not UNSET:
            field_dict["ThreadId"] = thread_id
        if source_key is not UNSET:
            field_dict["SourceKey"] = source_key
        if thread_post_id is not UNSET:
            field_dict["ThreadPostId"] = thread_post_id
        if message_thread_id is not UNSET:
            field_dict["MessageThreadId"] = message_thread_id
        if item_id is not UNSET:
            field_dict["ItemId"] = item_id
        if card is not UNSET:
            field_dict["Card"] = card
        if update_due_utc is not UNSET:
            field_dict["UpdateDueUtc"] = update_due_utc
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if author_name is not UNSET:
            field_dict["AuthorName"] = author_name
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if provider_message_id is not UNSET:
            field_dict["ProviderMessageId"] = provider_message_id
        if error_code is not UNSET:
            field_dict["ErrorCode"] = error_code
        if error is not UNSET:
            field_dict["Error"] = error
        if sent_utc is not UNSET:
            field_dict["SentUtc"] = sent_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.chat_card import ChatCard  # noqa: PLC0415
        from ..models.chat_mention import ChatMention  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        connection_id = d.pop("ConnectionId")

        channel_id = d.pop("ChannelId")

        text = d.pop("Text")

        mentions = []
        _mentions = d.pop("Mentions")
        for mentions_item_data in _mentions:
            mentions_item = ChatMention.from_dict(mentions_item_data)

            mentions.append(mentions_item)

        card_version = d.pop("CardVersion")

        card_open = d.pop("CardOpen")

        state = ChatPostStateEnum(d.pop("State"))

        attempts = d.pop("Attempts")

        next_attempt_utc = datetime.datetime.fromisoformat(d.pop("NextAttemptUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_link_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        link_id = _parse_link_id(d.pop("LinkId", UNSET))

        def _parse_thread_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        thread_id = _parse_thread_id(d.pop("ThreadId", UNSET))

        def _parse_source_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_key = _parse_source_key(d.pop("SourceKey", UNSET))

        def _parse_thread_post_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        thread_post_id = _parse_thread_post_id(d.pop("ThreadPostId", UNSET))

        def _parse_message_thread_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_thread_id = _parse_message_thread_id(d.pop("MessageThreadId", UNSET))

        def _parse_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        item_id = _parse_item_id(d.pop("ItemId", UNSET))

        def _parse_card(data: object) -> ChatCard | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                card_type_0 = ChatCard.from_dict(data)

                return card_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatCard | None | Unset, data)

        card = _parse_card(d.pop("Card", UNSET))

        def _parse_update_due_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                update_due_utc_type_0 = datetime.datetime.fromisoformat(data)

                return update_due_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        update_due_utc = _parse_update_due_utc(d.pop("UpdateDueUtc", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_author_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        author_name = _parse_author_name(d.pop("AuthorName", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_provider_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        provider_message_id = _parse_provider_message_id(d.pop("ProviderMessageId", UNSET))

        def _parse_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_code = _parse_error_code(d.pop("ErrorCode", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_sent_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                sent_utc_type_0 = datetime.datetime.fromisoformat(data)

                return sent_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        sent_utc = _parse_sent_utc(d.pop("SentUtc", UNSET))

        chat_post = cls(
            id=id,
            tenant_id=tenant_id,
            connection_id=connection_id,
            channel_id=channel_id,
            text=text,
            mentions=mentions,
            card_version=card_version,
            card_open=card_open,
            state=state,
            attempts=attempts,
            next_attempt_utc=next_attempt_utc,
            created_utc=created_utc,
            link_id=link_id,
            thread_id=thread_id,
            source_key=source_key,
            thread_post_id=thread_post_id,
            message_thread_id=message_thread_id,
            item_id=item_id,
            card=card,
            update_due_utc=update_due_utc,
            employee_id=employee_id,
            author_name=author_name,
            lineage_id=lineage_id,
            conversation_id=conversation_id,
            provider_message_id=provider_message_id,
            error_code=error_code,
            error=error,
            sent_utc=sent_utc,
        )

        chat_post.additional_properties = d
        return chat_post

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
