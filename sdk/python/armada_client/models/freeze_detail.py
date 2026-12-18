from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.freeze import Freeze
    from ..models.freeze_work import FreezeWork


T = TypeVar("T", bound="FreezeDetail")

_WIRE_NAMES = camel_names(
    "Freeze",
    "Work",
    "Failures",
)


@_attrs_define
class FreezeDetail:
    """
    Attributes:
        freeze (Freeze):
        work (FreezeWork):
        failures (list[str]):
    """

    freeze: Freeze
    work: FreezeWork
    failures: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        freeze = self.freeze.to_dict()

        work = self.work.to_dict()

        failures = self.failures

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Freeze": freeze,
                "Work": work,
                "Failures": failures,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.freeze import Freeze  # noqa: PLC0415
        from ..models.freeze_work import FreezeWork  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        freeze = Freeze.from_dict(d.pop("Freeze"))

        work = FreezeWork.from_dict(d.pop("Work"))

        failures = cast(list[str], d.pop("Failures"))

        freeze_detail = cls(
            freeze=freeze,
            work=work,
            failures=failures,
        )

        freeze_detail.additional_properties = d
        return freeze_detail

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
