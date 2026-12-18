from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation_action_argument import ConversationActionArgument
    from ..models.conversation_action_arguments_schema_type_0 import ConversationActionArgumentsSchemaType0


T = TypeVar("T", bound="ConversationAction")

_WIRE_NAMES = camel_names(
    "Name",
    "Command",
    "Title",
    "Description",
    "ToolName",
    "ReadOnly",
    "RequiresTenantAdmin",
    "Arguments",
    "ArgumentsSchema",
)


@_attrs_define
class ConversationAction:
    """
    Attributes:
        name (str):
        command (str):
        title (str):
        description (str):
        tool_name (str):
        read_only (bool):
        requires_tenant_admin (bool):
        arguments (list[ConversationActionArgument]):
        arguments_schema (ConversationActionArgumentsSchemaType0 | None | Unset):
    """

    name: str
    command: str
    title: str
    description: str
    tool_name: str
    read_only: bool
    requires_tenant_admin: bool
    arguments: list[ConversationActionArgument]
    arguments_schema: ConversationActionArgumentsSchemaType0 | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.conversation_action_arguments_schema_type_0 import ConversationActionArgumentsSchemaType0  # noqa: PLC0415

        name = self.name

        command = self.command

        title = self.title

        description = self.description

        tool_name = self.tool_name

        read_only = self.read_only

        requires_tenant_admin = self.requires_tenant_admin

        arguments = []
        for arguments_item_data in self.arguments:
            arguments_item = arguments_item_data.to_dict()
            arguments.append(arguments_item)

        arguments_schema: dict[str, Any] | None | Unset
        if isinstance(self.arguments_schema, Unset):
            arguments_schema = UNSET
        elif isinstance(self.arguments_schema, ConversationActionArgumentsSchemaType0):
            arguments_schema = self.arguments_schema.to_dict()
        else:
            arguments_schema = self.arguments_schema

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Command": command,
                "Title": title,
                "Description": description,
                "ToolName": tool_name,
                "ReadOnly": read_only,
                "RequiresTenantAdmin": requires_tenant_admin,
                "Arguments": arguments,
            }
        )
        if arguments_schema is not UNSET:
            field_dict["ArgumentsSchema"] = arguments_schema

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_action_argument import ConversationActionArgument  # noqa: PLC0415
        from ..models.conversation_action_arguments_schema_type_0 import ConversationActionArgumentsSchemaType0  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        command = d.pop("Command")

        title = d.pop("Title")

        description = d.pop("Description")

        tool_name = d.pop("ToolName")

        read_only = d.pop("ReadOnly")

        requires_tenant_admin = d.pop("RequiresTenantAdmin")

        arguments = []
        _arguments = d.pop("Arguments")
        for arguments_item_data in _arguments:
            arguments_item = ConversationActionArgument.from_dict(arguments_item_data)

            arguments.append(arguments_item)

        def _parse_arguments_schema(data: object) -> ConversationActionArgumentsSchemaType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                arguments_schema_type_0 = ConversationActionArgumentsSchemaType0.from_dict(data)

                return arguments_schema_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationActionArgumentsSchemaType0 | None | Unset, data)

        arguments_schema = _parse_arguments_schema(d.pop("ArgumentsSchema", UNSET))

        conversation_action = cls(
            name=name,
            command=command,
            title=title,
            description=description,
            tool_name=tool_name,
            read_only=read_only,
            requires_tenant_admin=requires_tenant_admin,
            arguments=arguments,
            arguments_schema=arguments_schema,
        )

        conversation_action.additional_properties = d
        return conversation_action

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
