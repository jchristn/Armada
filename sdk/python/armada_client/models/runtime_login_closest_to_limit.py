from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_summary import RuntimeLoginSummary


T = TypeVar("T", bound="RuntimeLoginClosestToLimit")

_WIRE_NAMES = camel_names(
    "Login",
    "LeftPercent",
    "ResetsUtc",
)


@_attrs_define
class RuntimeLoginClosestToLimit:
    """
    Attributes:
        login (RuntimeLoginSummary):
        left_percent (float):
        resets_utc (datetime.datetime | None | Unset):
    """

    login: RuntimeLoginSummary
    left_percent: float
    resets_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login = self.login.to_dict()

        left_percent = self.left_percent

        resets_utc: None | str | Unset
        if isinstance(self.resets_utc, Unset):
            resets_utc = UNSET
        elif isinstance(self.resets_utc, datetime.datetime):
            resets_utc = utc_text(self.resets_utc)
        else:
            resets_utc = self.resets_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Login": login,
                "LeftPercent": left_percent,
            }
        )
        if resets_utc is not UNSET:
            field_dict["ResetsUtc"] = resets_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_summary import RuntimeLoginSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login = RuntimeLoginSummary.from_dict(d.pop("Login"))

        left_percent = d.pop("LeftPercent")

        def _parse_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        resets_utc = _parse_resets_utc(d.pop("ResetsUtc", UNSET))

        runtime_login_closest_to_limit = cls(
            login=login,
            left_percent=left_percent,
            resets_utc=resets_utc,
        )

        runtime_login_closest_to_limit.additional_properties = d
        return runtime_login_closest_to_limit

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
