from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationMoveRequest")

_WIRE_NAMES = camel_names(
    "ConversationIds",
    "FolderId",
    "BeforeConversationId",
)


@_attrs_define
class ConversationMoveRequest:
    """
    Attributes:
        conversation_ids (list[str] | Unset):
        folder_id (None | str | Unset):
        before_conversation_id (None | str | Unset):
    """

    conversation_ids: list[str] | Unset = UNSET
    folder_id: None | str | Unset = UNSET
    before_conversation_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        conversation_ids: list[str] | Unset = UNSET
        if not isinstance(self.conversation_ids, Unset):
            conversation_ids = self.conversation_ids

        folder_id: None | str | Unset
        if isinstance(self.folder_id, Unset):
            folder_id = UNSET
        else:
            folder_id = self.folder_id

        before_conversation_id: None | str | Unset
        if isinstance(self.before_conversation_id, Unset):
            before_conversation_id = UNSET
        else:
            before_conversation_id = self.before_conversation_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if conversation_ids is not UNSET:
            field_dict["ConversationIds"] = conversation_ids
        if folder_id is not UNSET:
            field_dict["FolderId"] = folder_id
        if before_conversation_id is not UNSET:
            field_dict["BeforeConversationId"] = before_conversation_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        conversation_ids = cast(list[str], d.pop("ConversationIds", UNSET))

        def _parse_folder_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        folder_id = _parse_folder_id(d.pop("FolderId", UNSET))

        def _parse_before_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        before_conversation_id = _parse_before_conversation_id(d.pop("BeforeConversationId", UNSET))

        conversation_move_request = cls(
            conversation_ids=conversation_ids,
            folder_id=folder_id,
            before_conversation_id=before_conversation_id,
        )

        conversation_move_request.additional_properties = d
        return conversation_move_request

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
