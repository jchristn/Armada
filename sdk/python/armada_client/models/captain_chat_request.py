from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_chat_message import CaptainChatMessage


T = TypeVar("T", bound="CaptainChatRequest")

_WIRE_NAMES = camel_names(
    "Message",
    "History",
    "TurnId",
    "ShowThinking",
)


@_attrs_define
class CaptainChatRequest:
    """
    Attributes:
        message (str | Unset):
        history (list[CaptainChatMessage] | Unset):
        turn_id (None | str | Unset):
        show_thinking (bool | Unset):
    """

    message: str | Unset = UNSET
    history: list[CaptainChatMessage] | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    show_thinking: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        message = self.message

        history: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.history, Unset):
            history = []
            for history_item_data in self.history:
                history_item = history_item_data.to_dict()
                history.append(history_item)

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        show_thinking = self.show_thinking

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if message is not UNSET:
            field_dict["Message"] = message
        if history is not UNSET:
            field_dict["History"] = history
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if show_thinking is not UNSET:
            field_dict["ShowThinking"] = show_thinking

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_chat_message import CaptainChatMessage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        message = d.pop("Message", UNSET)

        _history = d.pop("History", UNSET)
        history: list[CaptainChatMessage] | Unset = UNSET
        if _history is not UNSET:
            history = []
            for history_item_data in _history:
                history_item = CaptainChatMessage.from_dict(history_item_data)

                history.append(history_item)

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        show_thinking = d.pop("ShowThinking", UNSET)

        captain_chat_request = cls(
            message=message,
            history=history,
            turn_id=turn_id,
            show_thinking=show_thinking,
        )

        captain_chat_request.additional_properties = d
        return captain_chat_request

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
