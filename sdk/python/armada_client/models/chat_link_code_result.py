from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ChatLinkCodeResult")

_WIRE_NAMES = camel_names(
    "Code",
    "ExpiresUtc",
    "Instruction",
)


@_attrs_define
class ChatLinkCodeResult:
    """
    Attributes:
        code (str):
        expires_utc (datetime.datetime):
        instruction (str):
    """

    code: str
    expires_utc: datetime.datetime
    instruction: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code

        expires_utc = utc_text(self.expires_utc)

        instruction = self.instruction

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
                "ExpiresUtc": expires_utc,
                "Instruction": instruction,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = d.pop("Code")

        expires_utc = datetime.datetime.fromisoformat(d.pop("ExpiresUtc"))

        instruction = d.pop("Instruction")

        chat_link_code_result = cls(
            code=code,
            expires_utc=expires_utc,
            instruction=instruction,
        )

        chat_link_code_result.additional_properties = d
        return chat_link_code_result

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
