from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_card_lint_code_enum import AgentCardLintCodeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AgentCardLintFinding")

_WIRE_NAMES = camel_names(
    "Code",
    "Message",
    "Field",
)


@_attrs_define
class AgentCardLintFinding:
    """
    Attributes:
        code (AgentCardLintCodeEnum):
        message (str):
        field (None | str | Unset):
    """

    code: AgentCardLintCodeEnum
    message: str
    field: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code.value

        message = self.message

        field: None | str | Unset
        if isinstance(self.field, Unset):
            field = UNSET
        else:
            field = self.field

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
                "Message": message,
            }
        )
        if field is not UNSET:
            field_dict["Field"] = field

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = AgentCardLintCodeEnum(d.pop("Code"))

        message = d.pop("Message")

        def _parse_field(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        field = _parse_field(d.pop("Field", UNSET))

        agent_card_lint_finding = cls(
            code=code,
            message=message,
            field=field,
        )

        agent_card_lint_finding.additional_properties = d
        return agent_card_lint_finding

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
