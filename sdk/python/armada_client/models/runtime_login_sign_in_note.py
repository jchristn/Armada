from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_sign_in_note_parameters import RuntimeLoginSignInNoteParameters


T = TypeVar("T", bound="RuntimeLoginSignInNote")

_WIRE_NAMES = camel_names(
    "Parameters",
    "Text",
    "Key",
    "Template",
)


@_attrs_define
class RuntimeLoginSignInNote:
    """
    Attributes:
        parameters (RuntimeLoginSignInNoteParameters):
        text (str):
        key (None | str | Unset):
        template (None | str | Unset):
    """

    parameters: RuntimeLoginSignInNoteParameters
    text: str
    key: None | str | Unset = UNSET
    template: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        parameters = self.parameters.to_dict()

        text = self.text

        key: None | str | Unset
        if isinstance(self.key, Unset):
            key = UNSET
        else:
            key = self.key

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Parameters": parameters,
                "Text": text,
            }
        )
        if key is not UNSET:
            field_dict["Key"] = key
        if template is not UNSET:
            field_dict["Template"] = template

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_sign_in_note_parameters import RuntimeLoginSignInNoteParameters  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        parameters = RuntimeLoginSignInNoteParameters.from_dict(d.pop("Parameters"))

        text = d.pop("Text")

        def _parse_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key = _parse_key(d.pop("Key", UNSET))

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        runtime_login_sign_in_note = cls(
            parameters=parameters,
            text=text,
            key=key,
            template=template,
        )

        runtime_login_sign_in_note.additional_properties = d
        return runtime_login_sign_in_note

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
