from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_grant_request_input import AuthorityGrantRequestInput


T = TypeVar("T", bound="AuthorityPreviewRequest")

_WIRE_NAMES = camel_names(
    "Tool",
    "Arguments",
    "Drafts",
)


@_attrs_define
class AuthorityPreviewRequest:
    """
    Attributes:
        tool (None | str | Unset):
        arguments (None | str | Unset):
        drafts (list[AuthorityGrantRequestInput] | Unset):
    """

    tool: None | str | Unset = UNSET
    arguments: None | str | Unset = UNSET
    drafts: list[AuthorityGrantRequestInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tool: None | str | Unset
        if isinstance(self.tool, Unset):
            tool = UNSET
        else:
            tool = self.tool

        arguments: None | str | Unset
        if isinstance(self.arguments, Unset):
            arguments = UNSET
        else:
            arguments = self.arguments

        drafts: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.drafts, Unset):
            drafts = []
            for drafts_item_data in self.drafts:
                drafts_item = drafts_item_data.to_dict()
                drafts.append(drafts_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tool is not UNSET:
            field_dict["Tool"] = tool
        if arguments is not UNSET:
            field_dict["Arguments"] = arguments
        if drafts is not UNSET:
            field_dict["Drafts"] = drafts

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_grant_request_input import AuthorityGrantRequestInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tool(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tool = _parse_tool(d.pop("Tool", UNSET))

        def _parse_arguments(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments = _parse_arguments(d.pop("Arguments", UNSET))

        _drafts = d.pop("Drafts", UNSET)
        drafts: list[AuthorityGrantRequestInput] | Unset = UNSET
        if _drafts is not UNSET:
            drafts = []
            for drafts_item_data in _drafts:
                drafts_item = AuthorityGrantRequestInput.from_dict(drafts_item_data)

                drafts.append(drafts_item)

        authority_preview_request = cls(
            tool=tool,
            arguments=arguments,
            drafts=drafts,
        )

        authority_preview_request.additional_properties = d
        return authority_preview_request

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
