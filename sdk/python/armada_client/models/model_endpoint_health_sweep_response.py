from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ModelEndpointHealthSweepResponse")

_WIRE_NAMES = camel_names(
    "DistinctBaseUrlsProbed",
)


@_attrs_define
class ModelEndpointHealthSweepResponse:
    """
    Attributes:
        distinct_base_urls_probed (int):
    """

    distinct_base_urls_probed: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        distinct_base_urls_probed = self.distinct_base_urls_probed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DistinctBaseUrlsProbed": distinct_base_urls_probed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        distinct_base_urls_probed = d.pop("DistinctBaseUrlsProbed")

        model_endpoint_health_sweep_response = cls(
            distinct_base_urls_probed=distinct_base_urls_probed,
        )

        model_endpoint_health_sweep_response.additional_properties = d
        return model_endpoint_health_sweep_response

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
