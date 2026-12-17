from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HistoricalTimelineEntry")

_WIRE_NAMES = camel_names(
    "Id",
    "SourceType",
    "SourceId",
    "Title",
    "OccurredUtc",
    "EntityType",
    "EntityId",
    "ObjectiveId",
    "VesselId",
    "EnvironmentId",
    "DeploymentId",
    "IncidentId",
    "MissionId",
    "VoyageId",
    "ActorId",
    "ActorDisplay",
    "Description",
    "Status",
    "Severity",
    "Route",
    "MetadataJson",
)


@_attrs_define
class HistoricalTimelineEntry:
    """
    Attributes:
        id (str):
        source_type (str):
        source_id (str):
        title (str):
        occurred_utc (datetime.datetime):
        entity_type (None | str | Unset):
        entity_id (None | str | Unset):
        objective_id (None | str | Unset):
        vessel_id (None | str | Unset):
        environment_id (None | str | Unset):
        deployment_id (None | str | Unset):
        incident_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        actor_id (None | str | Unset):
        actor_display (None | str | Unset):
        description (None | str | Unset):
        status (None | str | Unset):
        severity (None | str | Unset):
        route (None | str | Unset):
        metadata_json (None | str | Unset):
    """

    id: str
    source_type: str
    source_id: str
    title: str
    occurred_utc: datetime.datetime
    entity_type: None | str | Unset = UNSET
    entity_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    environment_id: None | str | Unset = UNSET
    deployment_id: None | str | Unset = UNSET
    incident_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    actor_id: None | str | Unset = UNSET
    actor_display: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    status: None | str | Unset = UNSET
    severity: None | str | Unset = UNSET
    route: None | str | Unset = UNSET
    metadata_json: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        source_type = self.source_type

        source_id = self.source_id

        title = self.title

        occurred_utc = utc_text(self.occurred_utc)

        entity_type: None | str | Unset
        if isinstance(self.entity_type, Unset):
            entity_type = UNSET
        else:
            entity_type = self.entity_type

        entity_id: None | str | Unset
        if isinstance(self.entity_id, Unset):
            entity_id = UNSET
        else:
            entity_id = self.entity_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        environment_id: None | str | Unset
        if isinstance(self.environment_id, Unset):
            environment_id = UNSET
        else:
            environment_id = self.environment_id

        deployment_id: None | str | Unset
        if isinstance(self.deployment_id, Unset):
            deployment_id = UNSET
        else:
            deployment_id = self.deployment_id

        incident_id: None | str | Unset
        if isinstance(self.incident_id, Unset):
            incident_id = UNSET
        else:
            incident_id = self.incident_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        actor_id: None | str | Unset
        if isinstance(self.actor_id, Unset):
            actor_id = UNSET
        else:
            actor_id = self.actor_id

        actor_display: None | str | Unset
        if isinstance(self.actor_display, Unset):
            actor_display = UNSET
        else:
            actor_display = self.actor_display

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        status: None | str | Unset
        if isinstance(self.status, Unset):
            status = UNSET
        else:
            status = self.status

        severity: None | str | Unset
        if isinstance(self.severity, Unset):
            severity = UNSET
        else:
            severity = self.severity

        route: None | str | Unset
        if isinstance(self.route, Unset):
            route = UNSET
        else:
            route = self.route

        metadata_json: None | str | Unset
        if isinstance(self.metadata_json, Unset):
            metadata_json = UNSET
        else:
            metadata_json = self.metadata_json

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "SourceType": source_type,
                "SourceId": source_id,
                "Title": title,
                "OccurredUtc": occurred_utc,
            }
        )
        if entity_type is not UNSET:
            field_dict["EntityType"] = entity_type
        if entity_id is not UNSET:
            field_dict["EntityId"] = entity_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if environment_id is not UNSET:
            field_dict["EnvironmentId"] = environment_id
        if deployment_id is not UNSET:
            field_dict["DeploymentId"] = deployment_id
        if incident_id is not UNSET:
            field_dict["IncidentId"] = incident_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if actor_id is not UNSET:
            field_dict["ActorId"] = actor_id
        if actor_display is not UNSET:
            field_dict["ActorDisplay"] = actor_display
        if description is not UNSET:
            field_dict["Description"] = description
        if status is not UNSET:
            field_dict["Status"] = status
        if severity is not UNSET:
            field_dict["Severity"] = severity
        if route is not UNSET:
            field_dict["Route"] = route
        if metadata_json is not UNSET:
            field_dict["MetadataJson"] = metadata_json

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        source_type = d.pop("SourceType")

        source_id = d.pop("SourceId")

        title = d.pop("Title")

        occurred_utc = datetime.datetime.fromisoformat(d.pop("OccurredUtc"))

        def _parse_entity_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_type = _parse_entity_type(d.pop("EntityType", UNSET))

        def _parse_entity_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_id = _parse_entity_id(d.pop("EntityId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_environment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_id = _parse_environment_id(d.pop("EnvironmentId", UNSET))

        def _parse_deployment_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_id = _parse_deployment_id(d.pop("DeploymentId", UNSET))

        def _parse_incident_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        incident_id = _parse_incident_id(d.pop("IncidentId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_actor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actor_id = _parse_actor_id(d.pop("ActorId", UNSET))

        def _parse_actor_display(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        actor_display = _parse_actor_display(d.pop("ActorDisplay", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_status(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        status = _parse_status(d.pop("Status", UNSET))

        def _parse_severity(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        severity = _parse_severity(d.pop("Severity", UNSET))

        def _parse_route(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        route = _parse_route(d.pop("Route", UNSET))

        def _parse_metadata_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        metadata_json = _parse_metadata_json(d.pop("MetadataJson", UNSET))

        historical_timeline_entry = cls(
            id=id,
            source_type=source_type,
            source_id=source_id,
            title=title,
            occurred_utc=occurred_utc,
            entity_type=entity_type,
            entity_id=entity_id,
            objective_id=objective_id,
            vessel_id=vessel_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            actor_id=actor_id,
            actor_display=actor_display,
            description=description,
            status=status,
            severity=severity,
            route=route,
            metadata_json=metadata_json,
        )

        historical_timeline_entry.additional_properties = d
        return historical_timeline_entry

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
