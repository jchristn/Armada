from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.vessel_health import VesselHealth
    from ..models.vessel_health_finding import VesselHealthFinding
    from ..models.vessel_health_override import VesselHealthOverride


T = TypeVar("T", bound="VesselHealthDetail")

_WIRE_NAMES = camel_names(
    "Health",
    "Findings",
    "DependencyCount",
    "Overrides",
)


@_attrs_define
class VesselHealthDetail:
    """
    Attributes:
        health (VesselHealth):
        findings (list[VesselHealthFinding]):
        dependency_count (int):
        overrides (list[VesselHealthOverride]):
    """

    health: VesselHealth
    findings: list[VesselHealthFinding]
    dependency_count: int
    overrides: list[VesselHealthOverride]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        health = self.health.to_dict()

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        dependency_count = self.dependency_count

        overrides = []
        for overrides_item_data in self.overrides:
            overrides_item = overrides_item_data.to_dict()
            overrides.append(overrides_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Health": health,
                "Findings": findings,
                "DependencyCount": dependency_count,
                "Overrides": overrides,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.vessel_health import VesselHealth  # noqa: PLC0415
        from ..models.vessel_health_finding import VesselHealthFinding  # noqa: PLC0415
        from ..models.vessel_health_override import VesselHealthOverride  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        health = VesselHealth.from_dict(d.pop("Health"))

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = VesselHealthFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        dependency_count = d.pop("DependencyCount")

        overrides = []
        _overrides = d.pop("Overrides")
        for overrides_item_data in _overrides:
            overrides_item = VesselHealthOverride.from_dict(overrides_item_data)

            overrides.append(overrides_item)

        vessel_health_detail = cls(
            health=health,
            findings=findings,
            dependency_count=dependency_count,
            overrides=overrides,
        )

        vessel_health_detail.additional_properties = d
        return vessel_health_detail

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
