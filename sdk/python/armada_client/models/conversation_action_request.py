from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation_action_request_arguments_type_0 import ConversationActionRequestArgumentsType0


T = TypeVar("T", bound="ConversationActionRequest")

_WIRE_NAMES = camel_names(
    "ToolName",
    "Arguments",
    "Propose",
)


@_attrs_define
class ConversationActionRequest:
    """
    Attributes:
        tool_name (str | Unset):
        arguments (ConversationActionRequestArgumentsType0 | None | Unset):
        propose (bool | Unset):
    """

    tool_name: str | Unset = UNSET
    arguments: ConversationActionRequestArgumentsType0 | None | Unset = UNSET
    propose: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.conversation_action_request_arguments_type_0 import ConversationActionRequestArgumentsType0  # noqa: PLC0415

        tool_name = self.tool_name

        arguments: dict[str, Any] | None | Unset
        if isinstance(self.arguments, Unset):
            arguments = UNSET
        elif isinstance(self.arguments, ConversationActionRequestArgumentsType0):
            arguments = self.arguments.to_dict()
        else:
            arguments = self.arguments

        propose = self.propose

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tool_name is not UNSET:
            field_dict["ToolName"] = tool_name
        if arguments is not UNSET:
            field_dict["Arguments"] = arguments
        if propose is not UNSET:
            field_dict["Propose"] = propose

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_action_request_arguments_type_0 import ConversationActionRequestArgumentsType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tool_name = d.pop("ToolName", UNSET)

        def _parse_arguments(data: object) -> ConversationActionRequestArgumentsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                arguments_type_0 = ConversationActionRequestArgumentsType0.from_dict(data)

                return arguments_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationActionRequestArgumentsType0 | None | Unset, data)

        arguments = _parse_arguments(d.pop("Arguments", UNSET))

        propose = d.pop("Propose", UNSET)

        conversation_action_request = cls(
            tool_name=tool_name,
            arguments=arguments,
            propose=propose,
        )

        conversation_action_request.additional_properties = d
        return conversation_action_request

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
